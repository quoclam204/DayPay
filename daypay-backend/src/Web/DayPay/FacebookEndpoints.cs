using DayPay.Domain.Entities;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;
using DayPay.Infrastructure.DayPay;
using Microsoft.EntityFrameworkCore;

namespace DayPay.Web.DayPay;

public sealed class FacebookFlowStore
{
    private readonly object _gate = new();
    private readonly Dictionary<string, (DateTimeOffset Expires, string Mode, Guid? UserId, string Proof)> _states = [];
    private readonly Dictionary<string, (DateTimeOffset Expires, string Mode, Guid? UserId, string Proof, string FacebookId, string Name)> _codes = [];

    private void Prune()
    {
        var now = DateTimeOffset.UtcNow;
        foreach (var key in _states.Where(x => x.Value.Expires < now).Select(x => x.Key).ToList()) _states.Remove(key);
        foreach (var key in _codes.Where(x => x.Value.Expires < now).Select(x => x.Key).ToList()) _codes.Remove(key);
    }

    public string AddState(string mode, Guid? userId, string proof)
    {
        var state = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)).Replace("+", "-").Replace("/", "_").TrimEnd('=');
        lock (_gate) { Prune(); _states[state] = (DateTimeOffset.UtcNow.AddMinutes(5), mode, userId, proof); }
        return state;
    }

    public (string Mode, Guid? UserId, string Proof)? TakeState(string state)
    {
        lock (_gate)
        {
            if (!_states.Remove(state, out var value) || value.Expires < DateTimeOffset.UtcNow) return null;
            return (value.Mode, value.UserId, value.Proof);
        }
    }

    public string AddCode(string mode, Guid? userId, string proof, string facebookId, string name)
    {
        var code = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)).Replace("+", "-").Replace("/", "_").TrimEnd('=');
        lock (_gate) { Prune(); _codes[code] = (DateTimeOffset.UtcNow.AddMinutes(5), mode, userId, proof, facebookId, name); }
        return code;
    }

    public (string Mode, Guid? UserId, string FacebookId, string Name)? TakeCode(string code, string proof)
    {
        lock (_gate)
        {
            if (!_codes.TryGetValue(code, out var value) || value.Expires < DateTimeOffset.UtcNow ||
                !CryptographicOperations.FixedTimeEquals(System.Text.Encoding.UTF8.GetBytes(value.Proof), System.Text.Encoding.UTF8.GetBytes(proof)))
                return null;
            _codes.Remove(code);
            return (value.Mode, value.UserId, value.FacebookId, value.Name);
        }
    }
}

public static class FacebookEndpoints
{
    public sealed record StartRequest(string Mode, string? Password);
    public sealed record CompleteRequest(string Code, string SessionProof);

    public static void Map(WebApplication app)
    {
        var g = app.MapGroup("/api/auth/facebook").WithTags("Facebook");
        g.MapPost("/start", Start);
        g.MapGet("/callback", Callback);
        g.MapPost("/complete", Complete);
        app.MapPost("/api/admin/users/{id:guid}/unlink-facebook", Unlink);
    }

    private static string GraphVersion(IConfiguration config)
    {
        var version = config["Facebook:GraphVersion"] ?? "v27.0";
        ApiSupport.Require(System.Text.RegularExpressions.Regex.IsMatch(version, @"^v[0-9]{1,2}\.0$"), 503, "Invalid Graph API version.");
        return version;
    }

    private static void Enabled(IConfiguration config) =>
        ApiSupport.Require(config.GetValue<bool>("Facebook:Enabled"), 503, "Facebook login is disabled.");

    private static (string AppId, string Secret, string Callback, string Client) Config(IConfiguration c)
    {
        var id = c["Facebook:AppId"];
        var secret = c["Facebook:AppSecret"];
        var callback = c["Facebook:CallbackUrl"];
        var client = c["Facebook:ClientCompleteUrl"];
        ApiSupport.Require(!string.IsNullOrWhiteSpace(id) && !string.IsNullOrWhiteSpace(secret) &&
            Uri.TryCreate(callback, UriKind.Absolute, out var callbackUri) && callbackUri.Scheme == "https" &&
            Uri.TryCreate(client, UriKind.Absolute, out var clientUri) && clientUri.Scheme == "https", 503, "Facebook is not configured.");
        var allowed = c.GetSection("Facebook:AllowedClientRedirects").Get<string[]>() ?? [];
        ApiSupport.Require(allowed.Contains(client, StringComparer.Ordinal), 503, "Facebook client redirect is not allowlisted.");
        return (id!, secret!, callback!, client!);
    }

    private static Task<IResult> Start(StartRequest input, HttpContext h, DayPayDbContext db, AuthService auth, FacebookFlowStore store, IConfiguration config) => ApiSupport.Run(async () =>
    {
        Enabled(config);
        var (appId, _, callback, _) = Config(config);
        ApiSupport.Require(input.Mode is "login" or "link", 400, "Invalid mode.");
        Guid? userId = null;
        if (input.Mode == "link")
        {
            var user = await auth.Require(h, db, 2);
            ApiSupport.Require(user.PasswordHash is not null && auth.Verify(user, input.Password ?? ""), 403, "Password verification required.");
            ApiSupport.Require(!await db.ExternalLogins.AnyAsync(x => x.UserId == user!.Id && x.Provider == "facebook"), 409, "Already linked.");
            userId = user.Id;
        }
        var proof = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
        var state = store.AddState(input.Mode, userId, proof);
        var url = "https://www.facebook.com/" + GraphVersion(config) + "/dialog/oauth?client_id=" + Uri.EscapeDataString(appId) +
            "&redirect_uri=" + Uri.EscapeDataString(callback) + "&response_type=code&scope=public_profile&state=" + Uri.EscapeDataString(state);
        return Results.Ok(new { authorizationUrl = url, sessionProof = proof });
    });

    private static Task<IResult> Callback(string? state, string? code, string? error, IConfiguration config, FacebookFlowStore store, IHttpClientFactory factory) => ApiSupport.Run(async () =>
    {
        Enabled(config);
        var (appId, secret, callback, client) = Config(config);
        ApiSupport.Require(error is null && !string.IsNullOrWhiteSpace(state) && !string.IsNullOrWhiteSpace(code), 400, "OAuth failed.");
        var pending = store.TakeState(state!);
        ApiSupport.Require(pending is not null, 400, "Invalid or expired OAuth state.");
        var http = factory.CreateClient("facebook");
        using var tokenResponse = await http.GetAsync("https://graph.facebook.com/" + GraphVersion(config) + "/oauth/access_token?client_id=" +
            Uri.EscapeDataString(appId) + "&client_secret=" + Uri.EscapeDataString(secret) +
            "&redirect_uri=" + Uri.EscapeDataString(callback) + "&code=" + Uri.EscapeDataString(code!));
        ApiSupport.Require(tokenResponse.IsSuccessStatusCode, 400, "Facebook verification failed.");
        using var tokenDoc = await JsonDocument.ParseAsync(await tokenResponse.Content.ReadAsStreamAsync());
        var accessToken = tokenDoc.RootElement.GetProperty("access_token").GetString();
        ApiSupport.Require(!string.IsNullOrWhiteSpace(accessToken), 400, "Facebook verification failed.");
        using var debugResponse = await http.GetAsync("https://graph.facebook.com/" + GraphVersion(config) + "/debug_token?input_token=" +
            Uri.EscapeDataString(accessToken!) + "&access_token=" + Uri.EscapeDataString(appId + "|" + secret));
        ApiSupport.Require(debugResponse.IsSuccessStatusCode, 400, "Facebook verification failed.");
        using var debugDoc = await JsonDocument.ParseAsync(await debugResponse.Content.ReadAsStreamAsync());
        var data = debugDoc.RootElement.GetProperty("data");
        data.TryGetProperty("user_id", out var uid);
        ApiSupport.Require(data.GetProperty("is_valid").GetBoolean() &&
            data.GetProperty("app_id").GetString() == appId &&
            !string.IsNullOrWhiteSpace(uid.GetString()), 400, "Facebook verification failed.");
        if (data.TryGetProperty("expires_at", out var expiresAt) && expiresAt.GetInt64() > 0)
            ApiSupport.Require(expiresAt.GetInt64() > DateTimeOffset.UtcNow.ToUnixTimeSeconds(), 400, "Facebook token expired.");
        var facebookId = uid.GetString()!;
        using var meRequest = new HttpRequestMessage(HttpMethod.Get, "https://graph.facebook.com/" + GraphVersion(config) + "/me?fields=id,name");
        meRequest.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", accessToken);
        using var meResponse = await http.SendAsync(meRequest);
        ApiSupport.Require(meResponse.IsSuccessStatusCode, 400, "Facebook verification failed.");
        using var meDoc = await JsonDocument.ParseAsync(await meResponse.Content.ReadAsStreamAsync());
        ApiSupport.Require(meDoc.RootElement.GetProperty("id").GetString() == facebookId, 400, "Facebook verification failed.");
        var name = meDoc.RootElement.GetProperty("name").GetString() ?? "Facebook User";
        var completeCode = store.AddCode(pending!.Value.Mode, pending.Value.UserId, pending.Value.Proof, facebookId, name);
        return Results.Redirect(client + (client.Contains('?') ? "&" : "?") + "code=" + Uri.EscapeDataString(completeCode));
    });

    private static Task<IResult> Complete(CompleteRequest input, DayPayDbContext db, AuthService auth, FacebookFlowStore store, IConfiguration config) => ApiSupport.Run(async () =>
    {
        Enabled(config);
        var data = store.TakeCode(input.Code, input.SessionProof);
        ApiSupport.Require(data is not null, 400, "Invalid or expired completion code.");
        var flow = data!.Value;
        await using var tx = await db.Database.BeginTransactionAsync();
        var link = await db.ExternalLogins.SingleOrDefaultAsync(x => x.Provider == "facebook" && x.ProviderUserId == flow.FacebookId);
        if (flow.Mode == "link")
        {
            ApiSupport.Require(flow.UserId is not null, 400, "Invalid link session.");
            var user = await db.Users.FromSqlInterpolated($"SELECT * FROM users WHERE id = {flow.UserId} FOR UPDATE").SingleOrDefaultAsync();
            ApiSupport.Require(user is { Status: 1, Role: 2 } && user.PasswordHash is not null, 403, "Cannot link account.");
            ApiSupport.Require(link is null && !await db.ExternalLogins.AnyAsync(x => x.UserId == user!.Id && x.Provider == "facebook"), 409, "Facebook identity is already linked.");
            db.ExternalLogins.Add(new ExternalLogin { UserId = user!.Id, ProviderUserId = flow.FacebookId });
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return Results.Ok(new { linked = true, userId = user!.Id });
        }
        AppUser account;
        if (link is null)
        {
            account = new AppUser { DisplayName = flow.Name[..Math.Min(100, flow.Name.Length)], Role = 2, Status = 0 };
            db.Users.Add(account);
            db.ExternalLogins.Add(new ExternalLogin { UserId = account.Id, ProviderUserId = flow.FacebookId });
            await db.SaveChangesAsync();
        }
        else account = await db.Users.SingleAsync(x => x.Id == link.UserId);
        await tx.CommitAsync();
        if (account.Status != 1) return Results.Ok(new { status = account.Status == 0 ? "Pending" : "Locked" });
        return Results.Ok(new { accessToken = auth.Issue(account), tokenType = "Bearer", role = account.Role, status = account.Status });
    });

    private static Task<IResult> Unlink(Guid id, HttpContext h, DayPayDbContext db, AuthService auth) => ApiSupport.Run(async () =>
    {
        var actor = await auth.Require(h, db, 1);
        await using var tx = await db.Database.BeginTransactionAsync();
        var target = await db.Users.FromSqlInterpolated($"SELECT * FROM users WHERE id = {id} FOR UPDATE").SingleOrDefaultAsync();
        ApiSupport.Require(target is not null, 404, "User not found.");
        ApiSupport.Require(target!.Role == 2, 403, "Cannot manage an Admin.");
        ApiSupport.Require(target.PasswordHash is not null, 409, "Password login required before unlink.");
        var link = await db.ExternalLogins.SingleOrDefaultAsync(x => x.UserId == id && x.Provider == "facebook");
        ApiSupport.Require(link is not null, 409, "Facebook is not linked.");
        db.ExternalLogins.Remove(link!);
        target.TokenVersion++;
        target.UpdatedAt = DateTimeOffset.UtcNow;
        db.AdminAuditLogs.Add(new AdminAuditLog { ActorUserId = actor.Id, TargetUserId = id, Action = "unlink_facebook" });
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return Results.NoContent();
    });
}
