using DayPay.Domain.Entities;
using DayPay.Infrastructure.DayPay;
using DayPay.Web.DayPay;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.HttpOverrides;
using System.Net;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);
builder.AddServiceDefaults();
builder.AddKeyVaultIfConfigured();

var connection = builder.Configuration.GetConnectionString("DayPayDb");
if (string.IsNullOrWhiteSpace(connection))
    throw new InvalidOperationException("ConnectionStrings:DayPayDb is required.");

builder.Services.AddDbContext<DayPayDbContext>(options => options.UseNpgsql(connection));
builder.Services.AddScoped<IPasswordHasher<AppUser>, PasswordHasher<AppUser>>();
builder.Services.AddScoped<AuthService>();
builder.Services.AddSingleton<LoginLimiter>();
builder.Services.AddSingleton<FacebookFlowStore>();
builder.Services.AddHttpClient("facebook", c => c.Timeout = TimeSpan.FromSeconds(10));
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    foreach (var value in builder.Configuration.GetSection("Security:KnownProxies").Get<string[]>() ?? [])
        if (IPAddress.TryParse(value, out var address)) options.KnownProxies.Add(address);
});

var origins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(options => options.AddPolicy("web", policy =>
{
    if (origins.Length > 0) policy.WithOrigins(origins).AllowAnyHeader().AllowAnyMethod();
}));

var app = builder.Build();
await using (var scope = app.Services.CreateAsyncScope())
{
    var db = scope.ServiceProvider.GetRequiredService<DayPayDbContext>();
    if (builder.Configuration.GetValue<bool>("Database:AutoMigrate"))
        await db.Database.MigrateAsync();
    if (!await db.Users.AnyAsync(x => x.Role == 1))
    {
        var username = builder.Configuration["Bootstrap:Username"];
        var password = builder.Configuration["Bootstrap:Password"];
        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            throw new InvalidOperationException("Bootstrap:Username and Bootstrap:Password are required for the initial Admin.");
        var admin = new AppUser
        {
            Username = PasswordPolicy.Username(username), DisplayName = "Administrator", Role = 1, Status = 1
        };
        scope.ServiceProvider.GetRequiredService<AuthService>().SetPassword(admin, password, false);
        db.Users.Add(admin);
        await db.SaveChangesAsync();
    }
}

app.UseForwardedHeaders();
if (!app.Environment.IsDevelopment()) app.UseHsts();
app.UseHttpsRedirection();
app.UseCors("web");
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}
app.MapDefaultEndpoints();
AuthEndpoints.Map(app);
PeriodEndpoints.Map(app);
AdminEndpoints.Map(app);
FacebookEndpoints.Map(app);
app.Run();

public partial class Program;
