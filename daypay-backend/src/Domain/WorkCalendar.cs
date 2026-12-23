namespace DayPay.Domain;

public static class WorkCalendar
{
    private static readonly TimeZoneInfo VietnamZone = TimeZoneInfo.FindSystemTimeZoneById("Asia/Ho_Chi_Minh");

    public static DateOnly VietnamDate(DateTimeOffset instant) =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(instant, VietnamZone).DateTime);

    public static DateOnly Today() => VietnamDate(DateTimeOffset.UtcNow);
}
