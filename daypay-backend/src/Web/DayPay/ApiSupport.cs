using DayPay.Infrastructure.DayPay;
using Microsoft.EntityFrameworkCore;

namespace DayPay.Web.DayPay;

public sealed class ApiFailure(int status, string message) : Exception(message)
{
    public int Status { get; } = status;
}

public static class ApiSupport
{
    public static DateOnly TodayVietnam() => global::DayPay.Domain.WorkCalendar.Today();

    public static IResult Handle(Exception ex)
    {
        if (ex is ApiFailure failure) return Results.Problem(failure.Message, statusCode: failure.Status);
        if (ex is DbUpdateException db && db.InnerException is Npgsql.PostgresException pg && pg.SqlState == "23505")
            return Results.Problem("Conflict.", statusCode: 409);
        return Results.Problem("Internal server error.", statusCode: 500);
    }

    public static async Task<IResult> Run(Func<Task<IResult>> action)
    {
        try { return await action(); }
        catch (Exception ex) { return Handle(ex); }
    }

    public static void Require(bool condition, int status, string message)
    {
        if (!condition) throw new ApiFailure(status, message);
    }
}
