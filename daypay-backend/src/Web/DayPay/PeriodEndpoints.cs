using DayPay.Domain.Entities;
using System.Globalization;
using DayPay.Infrastructure.DayPay;
using Microsoft.EntityFrameworkCore;

namespace DayPay.Web.DayPay;

public static class PeriodEndpoints
{
    public sealed record CreateRequest(DateOnly StartDate, decimal DailyRate);
    public sealed record CloseRequest(long ExpectedVersion);

    public static void Map(WebApplication app)
    {
        var g = app.MapGroup("/api/periods").WithTags("Periods");
        g.MapGet("/current", Current);
        g.MapGet("", History);
        g.MapPost("", Create);
        g.MapGet("/{id:guid}", Get);
        g.MapDelete("/{id:guid}", Cancel);
        g.MapGet("/{id:guid}/attendances", Attendances);
        g.MapPut("/{id:guid}/attendances/{date}", PutAttendance);
        g.MapDelete("/{id:guid}/attendances/{date}", DeleteAttendance);
        g.MapPost("/{id:guid}/close", Close);
    }

    private static async Task<WorkPeriod> Owned(DayPayDbContext db, Guid id, Guid userId, bool locked = false)
    {
        var period = locked
            ? await db.WorkPeriods.FromSqlInterpolated($"SELECT * FROM work_periods WHERE id = {id} FOR UPDATE").SingleOrDefaultAsync()
            : await db.WorkPeriods.FindAsync(id);
        ApiSupport.Require(period is not null && period.UserId == userId, 404, "Period not found.");
        return period!;
    }

    private static DateOnly Date(string value)
    {
        ApiSupport.Require(DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date), 400, "Invalid date.");
        return date;
    }

    public static async Task<object> Snapshot(DayPayDbContext db, WorkPeriod period)
    {
        var count = period.Status == 1
            ? period.ClosedDayCount!.Value
            : await db.Attendances.CountAsync(x => x.WorkPeriodId == period.Id);
        var total = period.Status == 1 ? period.ClosedTotal!.Value : count * period.DailyRate;
        return new
        {
            period.Id, period.StartDate, period.EndDate, period.DailyRate, period.Status,
            dayCount = count, totalAmount = total, period.ClosedAt, period.Version
        };
    }

    private static Task<IResult> Current(HttpContext http, DayPayDbContext db, AuthService auth) => ApiSupport.Run(async () =>
    {
        var user = await auth.Require(http, db, 2);
        var period = await db.WorkPeriods.SingleOrDefaultAsync(x => x.UserId == user.Id && x.Status == 0);
        return Results.Ok(period is null ? null : await Snapshot(db, period));
    });

    private static Task<IResult> History(HttpContext http, DayPayDbContext db, AuthService auth, string? status) => ApiSupport.Run(async () =>
    {
        var user = await auth.Require(http, db, 2);
        ApiSupport.Require(status is null or "closed", 400, "Invalid status.");
        var periods = await db.WorkPeriods.Where(x => x.UserId == user.Id && x.Status == 1)
            .OrderByDescending(x => x.StartDate).ToListAsync();
        var result = new List<object>();
        foreach (var period in periods) result.Add(await Snapshot(db, period));
        return Results.Ok(result);
    });

    private static Task<IResult> Create(CreateRequest input, HttpContext http, DayPayDbContext db, AuthService auth) => ApiSupport.Run(async () =>
    {
        var user = await auth.Require(http, db, 2);
        ApiSupport.Require(input.StartDate <= ApiSupport.TodayVietnam(), 400, "Start date is in the future.");
        ApiSupport.Require(input.DailyRate > 0 && input.DailyRate == decimal.Truncate(input.DailyRate) && input.DailyRate <= 999999999999m, 400, "Invalid daily rate.");
        await using var tx = await db.Database.BeginTransactionAsync();
        await db.Users.FromSqlInterpolated($"SELECT * FROM users WHERE id = {user.Id} FOR UPDATE").SingleAsync();
        ApiSupport.Require(!await db.WorkPeriods.AnyAsync(x => x.UserId == user.Id && x.Status == 0), 409, "Open period already exists.");
        var latest = await db.WorkPeriods.Where(x => x.UserId == user.Id && x.Status == 1)
            .OrderByDescending(x => x.EndDate).Select(x => x.EndDate).FirstOrDefaultAsync();
        ApiSupport.Require(latest is null || input.StartDate > latest, 400, "Start date must follow the last closed period.");
        var period = new WorkPeriod { UserId = user.Id, StartDate = input.StartDate, DailyRate = input.DailyRate };
        db.WorkPeriods.Add(period);
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return Results.Created($"/api/periods/{period.Id}", await Snapshot(db, period));
    });

    private static Task<IResult> Get(Guid id, HttpContext http, DayPayDbContext db, AuthService auth) => ApiSupport.Run(async () =>
    {
        var user = await auth.Require(http, db, 2);
        return Results.Ok(await Snapshot(db, await Owned(db, id, user.Id)));
    });

    private static Task<IResult> Attendances(Guid id, string? from, string? to, HttpContext http, DayPayDbContext db, AuthService auth) => ApiSupport.Run(async () =>
    {
        var user = await auth.Require(http, db, 2);
        await Owned(db, id, user.Id);
        var fromDate = from is null ? DateOnly.MinValue : Date(from);
        var toDate = to is null ? DateOnly.MaxValue : Date(to);
        ApiSupport.Require(fromDate <= toDate, 400, "Invalid date range.");
        var days = await db.Attendances.Where(x => x.WorkPeriodId == id && x.WorkDate >= fromDate && x.WorkDate <= toDate)
            .OrderBy(x => x.WorkDate).Select(x => x.WorkDate).ToListAsync();
        return Results.Ok(days);
    });

    private static Task<IResult> PutAttendance(Guid id, string date, HttpContext http, DayPayDbContext db, AuthService auth) =>
        ChangeAttendance(id, date, http, db, auth, true);

    private static Task<IResult> DeleteAttendance(Guid id, string date, HttpContext http, DayPayDbContext db, AuthService auth) =>
        ChangeAttendance(id, date, http, db, auth, false);

    private static Task<IResult> ChangeAttendance(Guid id, string value, HttpContext http, DayPayDbContext db, AuthService auth, bool add) => ApiSupport.Run(async () =>
    {
        var user = await auth.Require(http, db, 2);
        var date = Date(value);
        await using var tx = await db.Database.BeginTransactionAsync();
        var period = await Owned(db, id, user.Id, true);
        ApiSupport.Require(period.Status == 0, 409, "Period is closed.");
        ApiSupport.Require(date >= period.StartDate && date <= ApiSupport.TodayVietnam(), 400, "Date is outside the period.");
        var existing = await db.Attendances.SingleOrDefaultAsync(x => x.WorkPeriodId == id && x.WorkDate == date);
        if (add && existing is null)
        {
            db.Attendances.Add(new Attendance { WorkPeriodId = id, WorkDate = date });
            period.Version++;
            await db.SaveChangesAsync();
        }
        else if (!add && existing is not null)
        {
            db.Attendances.Remove(existing);
            period.Version++;
            await db.SaveChangesAsync();
        }
        await tx.CommitAsync();
        return Results.Ok(await Snapshot(db, period));
    });

    private static Task<IResult> Cancel(Guid id, HttpContext http, DayPayDbContext db, AuthService auth) => ApiSupport.Run(async () =>
    {
        var user = await auth.Require(http, db, 2);
        await using var tx = await db.Database.BeginTransactionAsync();
        var period = await Owned(db, id, user.Id, true);
        ApiSupport.Require(period.Status == 0 && !await db.Attendances.AnyAsync(x => x.WorkPeriodId == id), 409, "Only an empty open period can be canceled.");
        db.WorkPeriods.Remove(period);
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return Results.NoContent();
    });

    private static Task<IResult> Close(Guid id, CloseRequest input, HttpContext http, DayPayDbContext db, AuthService auth) => ApiSupport.Run(async () =>
    {
        var user = await auth.Require(http, db, 2);
        await using var tx = await db.Database.BeginTransactionAsync();
        var period = await Owned(db, id, user.Id, true);
        ApiSupport.Require(period.Status == 0 && period.Version == input.ExpectedVersion, 409, "Period changed. Reload and review before closing.");
        var dates = await db.Attendances.Where(x => x.WorkPeriodId == id).Select(x => x.WorkDate).ToListAsync();
        ApiSupport.Require(dates.Count > 0, 409, "Cannot close an empty period.");
        period.EndDate = dates.Max();
        period.ClosedDayCount = dates.Count;
        period.ClosedTotal = dates.Count * period.DailyRate;
        period.ClosedAt = DateTimeOffset.UtcNow;
        period.Status = 1;
        period.Version++;
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return Results.Ok(await Snapshot(db, period));
    });
}
