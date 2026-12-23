using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace DayPay.Infrastructure.DayPay;

public sealed class DayPayDesignTimeFactory : IDesignTimeDbContextFactory<DayPayDbContext>
{
    public DayPayDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<DayPayDbContext>()
            .UseNpgsql(Environment.GetEnvironmentVariable("DAYPAY_MIGRATION_CONNECTION") ?? "Host=127.0.0.1;Port=1;Database=design;Username=design")
            .Options;
        return new DayPayDbContext(options);
    }
}
