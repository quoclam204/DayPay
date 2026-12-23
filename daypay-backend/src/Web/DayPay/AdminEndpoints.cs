using DayPay.Domain.Entities;
using DayPay.Infrastructure.DayPay;
using Microsoft.EntityFrameworkCore;

namespace DayPay.Web.DayPay;

public static class AdminEndpoints
{
    public sealed record CreateUserRequest(string DisplayName, string Username, string? TemporaryPassword);
    public sealed record ResetPasswordRequest(string? TemporaryPassword, string? Username);

    public static void Map(WebApplication app)
    {
        var g = app.MapGroup("/api/admin").WithTags("Admin");
        g.MapGet("/dashboard", Dashboard);
        g.MapGet("/users", ListUsers);
        g.MapPost("/users", CreateUser);
        g.MapGet("/users/{id:guid}", GetUser);
        g.MapPost("/users/{id:guid}/approve", (Guid id, HttpContext h, DayPayDbContext d, AuthService a) => ChangeStatus(id, h, d, a, "approve"));
        g.MapPost("/users/{id:guid}/lock", (Guid id, HttpContext h, DayPayDbContext d, AuthService a) => ChangeStatus(id, h, d, a, "lock"));
        g.MapPost("/users/{id:guid}/unlock", (Guid id, HttpContext h, DayPayDbContext d, AuthService a) => ChangeStatus(id, h, d, a, "unlock"));
        g.MapPost("/users/{id:guid}/reset-password", ResetPassword);
        g.MapGet("/users/{id:guid}/periods", UserPeriods);
        g.MapGet("/users/{id:guid}/periods/{periodId:guid}", UserPeriod);
        g.MapGet("/audit-logs", AuditLogs);
    }

    private static object UserView(AppUser u, bool facebook) => new
    {
        u.Id, u.Username, u.DisplayName, u.Role, u.Status, u.StatusBeforeLock,
        u.MustChangePassword, hasPassword = u.PasswordHash is not null, hasFacebook = facebook,
        u.CreatedAt, u.UpdatedAt
    };

    private static async Task<AppUser> Target(DayPayDbContext db, Guid id, bool locked = false)
    {
        var target = locked
            ? await db.Users.FromSqlInterpolated($"SELECT * FROM users WHERE id = {id} FOR UPDATE").SingleOrDefaultAsync()
            : await db.Users.FindAsync(id);
        ApiSupport.Require(target is not null, 404, "User not found.");
        ApiSupport.Require(target!.Role == 2, 403, "Cannot manage an Admin.");
        return target;
    }

    private static void Audit(DayPayDbContext db, AppUser actor, AppUser target, string action) =>
        db.AdminAuditLogs.Add(new AdminAuditLog { ActorUserId = actor.Id, TargetUserId = target.Id, Action = action });

    private static Task<IResult> Dashboard(HttpContext h, DayPayDbContext db, AuthService auth) => ApiSupport.Run(async () =>
    {
        await auth.Require(h, db, 1);
        var pending = await db.Users.CountAsync(x => x.Role == 2 && x.Status == 0);
        var active = await db.Users.CountAsync(x => x.Role == 2 && x.Status == 1);
        var locked = await db.Users.CountAsync(x => x.Role == 2 && x.Status == 2);
        var open = await db.WorkPeriods.Where(x => x.Status == 0).Select(x => new { x.Id, x.DailyRate }).ToListAsync();
        var totalDays = 0;
        decimal totalAmount = 0;
        foreach (var period in open)
        {
            var count = await db.Attendances.CountAsync(x => x.WorkPeriodId == period.Id);
            totalDays += count;
            totalAmount += count * period.DailyRate;
        }
        return Results.Ok(new { userCount = pending + active + locked, pending, active, locked, openPeriods = open.Count, totalDays, totalAmount });
    });

    private static Task<IResult> ListUsers(HttpContext h, DayPayDbContext db, AuthService auth, string? search, short? status, int page = 1, int pageSize = 20) => ApiSupport.Run(async () =>
    {
        await auth.Require(h, db, 1);
        ApiSupport.Require(page > 0 && pageSize is >= 1 and <= 100 && (status is null or 0 or 1 or 2), 400, "Invalid paging or status.");
        var q = db.Users.Where(x => x.Role == 2);
        if (!string.IsNullOrWhiteSpace(search)) q = q.Where(x => x.DisplayName.ToLower().Contains(search.Trim().ToLower()));
        if (status is not null) q = q.Where(x => x.Status == status);
        var total = await q.CountAsync();
        var users = await q.OrderBy(x => x.DisplayName).ThenBy(x => x.Id).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
        var ids = users.Select(x => x.Id).ToList();
        var facebookIds = await db.ExternalLogins.Where(x => ids.Contains(x.UserId) && x.Provider == "facebook").Select(x => x.UserId).ToListAsync();
        return Results.Ok(new { total, page, pageSize, items = users.Select(x => UserView(x, facebookIds.Contains(x.Id))) });
    });

    private static Task<IResult> CreateUser(CreateUserRequest input, HttpContext h, DayPayDbContext db, AuthService auth) => ApiSupport.Run(async () =>
    {
        var actor = await auth.Require(h, db, 1);
        var name = input.DisplayName?.Trim() ?? "";
        ApiSupport.Require(name.Length is >= 1 and <= 100, 400, "Invalid display name.");
        var username = PasswordPolicy.Username(input.Username);
        var password = input.TemporaryPassword ?? AuthService.GenerateTemporaryPassword();
        PasswordPolicy.Validate(password, username);
        await using var tx = await db.Database.BeginTransactionAsync();
        ApiSupport.Require(!await db.Users.AnyAsync(x => x.Username == username), 409, "Username already exists.");
        var target = new AppUser { Username = username, DisplayName = name, Role = 2, Status = 1 };
        auth.SetPassword(target, password, true);
        db.Users.Add(target);
        Audit(db, actor, target, "create_user");
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return Results.Created($"/api/admin/users/{target.Id}", new { user = UserView(target, false), temporaryPassword = password });
    });

    private static Task<IResult> GetUser(Guid id, HttpContext h, DayPayDbContext db, AuthService auth) => ApiSupport.Run(async () =>
    {
        await auth.Require(h, db, 1);
        var target = await Target(db, id);
        return Results.Ok(UserView(target, await db.ExternalLogins.AnyAsync(x => x.UserId == id && x.Provider == "facebook")));
    });

    private static Task<IResult> ChangeStatus(Guid id, HttpContext h, DayPayDbContext db, AuthService auth, string action) => ApiSupport.Run(async () =>
    {
        var actor = await auth.Require(h, db, 1);
        await using var tx = await db.Database.BeginTransactionAsync();
        var target = await Target(db, id, true);
        if (action == "approve")
        {
            ApiSupport.Require(target.Status == 0, 409, "User is not Pending.");
            target.Status = 1;
        }
        else if (action == "lock")
        {
            ApiSupport.Require(target.Status is 0 or 1, 409, "User is already Locked.");
            target.StatusBeforeLock = target.Status;
            target.Status = 2;
        }
        else
        {
            ApiSupport.Require(target.Status == 2 && target.StatusBeforeLock is 0 or 1, 409, "User is not Locked.");
            target.Status = target.StatusBeforeLock!.Value;
            target.StatusBeforeLock = null;
        }
        target.TokenVersion++;
        target.UpdatedAt = DateTimeOffset.UtcNow;
        Audit(db, actor, target, action);
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return Results.Ok(UserView(target, await db.ExternalLogins.AnyAsync(x => x.UserId == id && x.Provider == "facebook")));
    });

    private static Task<IResult> ResetPassword(Guid id, ResetPasswordRequest input, HttpContext h, DayPayDbContext db, AuthService auth) => ApiSupport.Run(async () =>
    {
        var actor = await auth.Require(h, db, 1);
        await using var tx = await db.Database.BeginTransactionAsync();
        var target = await Target(db, id, true);
        if (target.PasswordHash is null)
        {
            ApiSupport.Require(await db.ExternalLogins.AnyAsync(x => x.UserId == id && x.Provider == "facebook"), 409, "No login method.");
            target.Username = PasswordPolicy.Username(input.Username);
            ApiSupport.Require(!await db.Users.AnyAsync(x => x.Username == target.Username && x.Id != id), 409, "Username already exists.");
        }
        var password = input.TemporaryPassword ?? AuthService.GenerateTemporaryPassword();
        auth.SetPassword(target, password, true);
        Audit(db, actor, target, "reset_password");
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return Results.Ok(new { user = UserView(target, await db.ExternalLogins.AnyAsync(x => x.UserId == id && x.Provider == "facebook")), temporaryPassword = password });
    });

    private static Task<IResult> UserPeriods(Guid id, HttpContext h, DayPayDbContext db, AuthService auth) => ApiSupport.Run(async () =>
    {
        await auth.Require(h, db, 1);
        await Target(db, id);
        var periods = await db.WorkPeriods.Where(x => x.UserId == id).OrderByDescending(x => x.StartDate).ToListAsync();
        var results = new List<object>();
        foreach (var period in periods) results.Add(await PeriodEndpoints.Snapshot(db, period));
        return Results.Ok(results);
    });

    private static Task<IResult> UserPeriod(Guid id, Guid periodId, HttpContext h, DayPayDbContext db, AuthService auth) => ApiSupport.Run(async () =>
    {
        await auth.Require(h, db, 1);
        await Target(db, id);
        var period = await db.WorkPeriods.SingleOrDefaultAsync(x => x.Id == periodId && x.UserId == id);
        ApiSupport.Require(period is not null, 404, "Period not found.");
        var days = await db.Attendances.Where(x => x.WorkPeriodId == periodId).OrderBy(x => x.WorkDate).Select(x => x.WorkDate).ToListAsync();
        return Results.Ok(new { period = await PeriodEndpoints.Snapshot(db, period!), attendances = days });
    });

    private static Task<IResult> AuditLogs(HttpContext h, DayPayDbContext db, AuthService auth, Guid? userId, int page = 1, int pageSize = 20) => ApiSupport.Run(async () =>
    {
        await auth.Require(h, db, 1);
        ApiSupport.Require(page > 0 && pageSize is >= 1 and <= 100, 400, "Invalid paging.");
        var q = db.AdminAuditLogs.AsQueryable();
        if (userId is not null) q = q.Where(x => x.TargetUserId == userId);
        var total = await q.CountAsync();
        var logs = await q.OrderByDescending(x => x.CreatedAt).ThenByDescending(x => x.Id)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(x => new { x.Id, x.ActorUserId, x.TargetUserId, x.Action, x.CreatedAt }).ToListAsync();
        return Results.Ok(new { total, page, pageSize, items = logs });
    });
}
