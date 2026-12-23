namespace DayPay.Domain.Entities;

public sealed class AppUser
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string? Username { get; set; }
    public string DisplayName { get; set; } = "";
    public string? PasswordHash { get; set; }
    public short Role { get; set; } = 2;
    public short Status { get; set; } = 1;
    public short? StatusBeforeLock { get; set; }
    public bool MustChangePassword { get; set; }
    public DateTimeOffset? TempPasswordExpiresAt { get; set; }
    public long TokenVersion { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class ExternalLogin
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid UserId { get; set; }
    public string Provider { get; set; } = "facebook";
    public string ProviderUserId { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class AdminAuditLog
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ActorUserId { get; set; }
    public Guid TargetUserId { get; set; }
    public string Action { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class WorkPeriod
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid UserId { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
    public decimal DailyRate { get; set; }
    public short Status { get; set; }
    public int? ClosedDayCount { get; set; }
    public decimal? ClosedTotal { get; set; }
    public DateTimeOffset? ClosedAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public long Version { get; set; }
}

public sealed class Attendance
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid WorkPeriodId { get; set; }
    public DateOnly WorkDate { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
