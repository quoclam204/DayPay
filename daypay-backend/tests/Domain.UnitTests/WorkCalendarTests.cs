using DayPay.Domain;
using NUnit.Framework;
using Shouldly;

namespace DayPay.Domain.UnitTests;

public sealed class WorkCalendarTests
{
    [Test]
    public void UsesVietnameseDateOnBothSidesOfMidnight()
    {
        WorkCalendar.VietnamDate(new DateTimeOffset(2026, 12, 21, 16, 59, 59, TimeSpan.Zero))
            .ShouldBe(new DateOnly(2026, 12, 21));
        WorkCalendar.VietnamDate(new DateTimeOffset(2026, 12, 21, 17, 0, 0, TimeSpan.Zero))
            .ShouldBe(new DateOnly(2026, 12, 22));
    }
}
