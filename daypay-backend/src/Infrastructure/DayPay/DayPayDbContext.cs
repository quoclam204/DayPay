using DayPay.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace DayPay.Infrastructure.DayPay;

public sealed class DayPayDbContext(DbContextOptions<DayPayDbContext> options) : DbContext(options)
{
    public DbSet<AppUser> Users => Set<AppUser>();
    public DbSet<ExternalLogin> ExternalLogins => Set<ExternalLogin>();
    public DbSet<AdminAuditLog> AdminAuditLogs => Set<AdminAuditLog>();
    public DbSet<WorkPeriod> WorkPeriods => Set<WorkPeriod>();
    public DbSet<Attendance> Attendances => Set<Attendance>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<AppUser>(e =>
        {
            e.ToTable("users", t =>
            {
                t.HasCheckConstraint("ck_users_role", "role IN (1,2)");
                t.HasCheckConstraint("ck_users_status", "status IN (0,1,2)");
                t.HasCheckConstraint("ck_users_lock", "(status = 2 AND status_before_lock IN (0,1)) OR (status <> 2 AND status_before_lock IS NULL)");
                t.HasCheckConstraint("ck_users_password_pair", "(username IS NULL AND password_hash IS NULL AND role = 2) OR (username IS NOT NULL AND password_hash IS NOT NULL)");
                t.HasCheckConstraint("ck_users_temp", "(must_change_password = true AND temp_password_expires_at IS NOT NULL) OR (must_change_password = false AND temp_password_expires_at IS NULL)");
            });
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.Username).HasColumnName("username").HasMaxLength(50);
            e.HasIndex(x => x.Username).IsUnique();
            e.Property(x => x.DisplayName).HasColumnName("display_name").HasMaxLength(100).IsRequired();
            e.Property(x => x.PasswordHash).HasColumnName("password_hash");
            e.Property(x => x.Role).HasColumnName("role");
            e.Property(x => x.Status).HasColumnName("status");
            e.Property(x => x.StatusBeforeLock).HasColumnName("status_before_lock");
            e.Property(x => x.MustChangePassword).HasColumnName("must_change_password");
            e.Property(x => x.TempPasswordExpiresAt).HasColumnName("temp_password_expires_at");
            e.Property(x => x.TokenVersion).HasColumnName("token_version");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at");
            e.HasIndex(x => new { x.Status, x.Role });
            e.HasIndex(x => x.Role).IsUnique().HasFilter("role = 1");
        });
        b.Entity<ExternalLogin>(e =>
        {
            e.ToTable("user_external_logins");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.UserId).HasColumnName("user_id");
            e.Property(x => x.Provider).HasColumnName("provider").HasMaxLength(50).IsRequired();
            e.Property(x => x.ProviderUserId).HasColumnName("provider_user_id").HasMaxLength(255).IsRequired();
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.HasOne<AppUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => new { x.Provider, x.ProviderUserId }).IsUnique();
            e.HasIndex(x => new { x.UserId, x.Provider }).IsUnique();
        });
        b.Entity<AdminAuditLog>(e =>
        {
            e.ToTable("admin_audit_logs");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.ActorUserId).HasColumnName("actor_user_id");
            e.Property(x => x.TargetUserId).HasColumnName("target_user_id");
            e.Property(x => x.Action).HasColumnName("action").HasMaxLength(50).IsRequired();
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.HasOne<AppUser>().WithMany().HasForeignKey(x => x.ActorUserId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<AppUser>().WithMany().HasForeignKey(x => x.TargetUserId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => new { x.TargetUserId, x.CreatedAt });
        });
        b.Entity<WorkPeriod>(e =>
        {
            e.ToTable("work_periods", t =>
            {
                t.HasCheckConstraint("ck_period_rate", "daily_rate > 0 AND daily_rate = trunc(daily_rate)");
                t.HasCheckConstraint("ck_period_status", "status IN (0,1)");
                t.HasCheckConstraint("ck_period_closed", "(status = 0 AND end_date IS NULL AND closed_day_count IS NULL AND closed_total IS NULL AND closed_at IS NULL) OR (status = 1 AND end_date >= start_date AND closed_day_count > 0 AND closed_total = closed_day_count * daily_rate AND closed_at IS NOT NULL)");
            });
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.UserId).HasColumnName("user_id");
            e.Property(x => x.StartDate).HasColumnName("start_date").HasColumnType("date");
            e.Property(x => x.EndDate).HasColumnName("end_date").HasColumnType("date");
            e.Property(x => x.DailyRate).HasColumnName("daily_rate").HasPrecision(12, 0);
            e.Property(x => x.Status).HasColumnName("status");
            e.Property(x => x.ClosedDayCount).HasColumnName("closed_day_count");
            e.Property(x => x.ClosedTotal).HasColumnName("closed_total").HasPrecision(18, 0);
            e.Property(x => x.ClosedAt).HasColumnName("closed_at");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.Property(x => x.Version).HasColumnName("version");
            e.HasOne<AppUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => x.UserId).IsUnique().HasFilter("status = 0");
            e.HasIndex(x => new { x.UserId, x.StartDate });
        });
        b.Entity<Attendance>(e =>
        {
            e.ToTable("attendances");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.WorkPeriodId).HasColumnName("work_period_id");
            e.Property(x => x.WorkDate).HasColumnName("work_date").HasColumnType("date");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.HasOne<WorkPeriod>().WithMany().HasForeignKey(x => x.WorkPeriodId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => new { x.WorkPeriodId, x.WorkDate }).IsUnique();
        });
    }
}
