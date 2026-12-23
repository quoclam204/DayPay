using DayPay.Domain.Entities;
using DayPay.Infrastructure.DayPay;
using Microsoft.EntityFrameworkCore;

namespace DayPay.Web.DayPay;

public static class AuthEndpoints
{
    public sealed record LoginRequest(string Username, string Password);
    public sealed record ChangePasswordRequest(string CurrentPassword, string NewPassword);

    public static void Map(WebApplication app)
    {
        var group = app.MapGroup("/api/auth").WithTags("Auth");
        group.MapPost("/login", Login);
        group.MapGet("/me", Me);
        group.MapPost("/change-password", ChangePassword);
        group.MapPost("/logout", Logout);
        group.MapPost("/logout-all", LogoutAll);
    }

    private static Task<IResult> Login(LoginRequest input, HttpContext http, DayPayDbContext db, AuthService auth, LoginLimiter limiter) => ApiSupport.Run(async () =>
    {
        var username = input.Username?.Trim().ToLowerInvariant() ?? "";
        var key = username + "|" + (http.Connection.RemoteIpAddress?.ToString() ?? "unknown");
        ApiSupport.Require(!limiter.IsBlocked(key), 429, "Too many attempts.");
        var user = await db.Users.SingleOrDefaultAsync(x => x.Username == username);
        if (user is null || !auth.Verify(user, input.Password ?? "") || user.Status != 1 ||
            (user.MustChangePassword && user.TempPasswordExpiresAt <= DateTimeOffset.UtcNow))
        {
            limiter.Fail(key);
            throw new ApiFailure(401, "Invalid credentials.");
        }
        limiter.Success(key);
        var temp = user.MustChangePassword;
        return Results.Ok(new { accessToken = auth.Issue(user, temp), tokenType = "Bearer", role = user.Role, status = user.Status, mustChangePassword = temp });
    });

    private static Task<IResult> Me(HttpContext http, DayPayDbContext db, AuthService auth) => ApiSupport.Run(async () =>
    {
        var user = await auth.Require(http, db, allowTemporary: true);
        return Results.Ok(new { user.Id, user.Username, user.DisplayName, user.Role, user.Status, user.MustChangePassword, hasPassword = user.PasswordHash is not null });
    });

    private static Task<IResult> ChangePassword(ChangePasswordRequest input, HttpContext http, DayPayDbContext db, AuthService auth) => ApiSupport.Run(async () =>
    {
        var user = await auth.Require(http, db, allowTemporary: true);
        ApiSupport.Require(auth.Verify(user, input.CurrentPassword ?? ""), 400, "Invalid password.");
        auth.SetPassword(user, input.NewPassword ?? "", false);
        await db.SaveChangesAsync();
        return Results.NoContent();
    });

    private static Task<IResult> Logout(HttpContext http, DayPayDbContext db, AuthService auth) => ApiSupport.Run(async () =>
    {
        await auth.Require(http, db, allowTemporary: true);
        return Results.NoContent();
    });

    private static Task<IResult> LogoutAll(HttpContext http, DayPayDbContext db, AuthService auth) => ApiSupport.Run(async () =>
    {
        var user = await auth.Require(http, db, allowTemporary: true);
        await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE users SET token_version = token_version + 1, updated_at = now() WHERE id = {user.Id}");
        return Results.NoContent();
    });
}
