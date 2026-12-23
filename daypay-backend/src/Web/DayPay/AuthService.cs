using DayPay.Domain.Entities;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using DayPay.Infrastructure.DayPay;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace DayPay.Web.DayPay;

public sealed class AuthService(IConfiguration configuration, IPasswordHasher<AppUser> hasher)
{
    private SymmetricSecurityKey Key()
    {
        var key = configuration["Jwt:SigningKey"];
        if (string.IsNullOrWhiteSpace(key) || Encoding.UTF8.GetByteCount(key) < 32)
            throw new InvalidOperationException("Jwt:SigningKey must be configured with at least 32 bytes.");
        return new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key));
    }

    public string Issue(AppUser user, bool temporary = false)
    {
        var expiry = temporary ? TimeSpan.FromMinutes(15) : user.Role == 1 ? TimeSpan.FromHours(12) : TimeSpan.FromDays(30);
        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new Claim("role", user.Role.ToString()),
            new Claim("tv", user.TokenVersion.ToString()),
            new Claim("purpose", temporary ? "password-change" : "access"),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };
        var token = new JwtSecurityToken(
            issuer: configuration["Jwt:Issuer"] ?? "DayPay",
            audience: configuration["Jwt:Audience"] ?? "DayPayClient",
            claims: claims,
            notBefore: DateTime.UtcNow,
            expires: DateTime.UtcNow.Add(expiry),
            signingCredentials: new SigningCredentials(Key(), SecurityAlgorithms.HmacSha256));
        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    public async Task<AppUser> Require(HttpContext http, DayPayDbContext db, short? role = null, bool allowTemporary = false)
    {
        var header = http.Request.Headers.Authorization.ToString();
        ApiSupport.Require(header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase), 401, "Unauthorized.");
        ClaimsPrincipal principal;
        try
        {
            principal = new JwtSecurityTokenHandler { MapInboundClaims = false }.ValidateToken(header[7..], new TokenValidationParameters
            {
                ValidateIssuerSigningKey = true, IssuerSigningKey = Key(),
                ValidateIssuer = true, ValidIssuer = configuration["Jwt:Issuer"] ?? "DayPay",
                ValidateAudience = true, ValidAudience = configuration["Jwt:Audience"] ?? "DayPayClient",
                ValidateLifetime = true, ClockSkew = TimeSpan.Zero
            }, out _);
        }
        catch (Exception ex) when (ex is SecurityTokenException or ArgumentException)
        {
            throw new ApiFailure(401, "Unauthorized.");
        }
        var idClaim = principal.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
        ApiSupport.Require(Guid.TryParse(idClaim, out var id), 401, "Unauthorized.");
        var user = await db.Users.FindAsync(id);
        ApiSupport.Require(user is { Status: 1 }, 401, "Unauthorized.");
        ApiSupport.Require(!user!.MustChangePassword || user.TempPasswordExpiresAt > DateTimeOffset.UtcNow, 401, "Unauthorized.");
        ApiSupport.Require(principal.FindFirst("tv")?.Value == user!.TokenVersion.ToString(), 401, "Unauthorized.");
        ApiSupport.Require(principal.FindFirst("role")?.Value == user.Role.ToString(), 401, "Unauthorized.");
        var temporary = principal.FindFirst("purpose")?.Value == "password-change";
        ApiSupport.Require(allowTemporary || (!temporary && !user.MustChangePassword), 403, "Password change required.");
        ApiSupport.Require(!temporary || user.MustChangePassword, 401, "Unauthorized.");
        ApiSupport.Require(role is null || user.Role == role, 403, "Forbidden.");
        return user;
    }

    public bool Verify(AppUser user, string password) =>
        user.PasswordHash is not null && hasher.VerifyHashedPassword(user, user.PasswordHash, password) != PasswordVerificationResult.Failed;

    public void SetPassword(AppUser user, string password, bool temporary)
    {
        PasswordPolicy.Validate(password, user.Username);
        user.PasswordHash = hasher.HashPassword(user, password);
        user.MustChangePassword = temporary;
        user.TempPasswordExpiresAt = temporary ? DateTimeOffset.UtcNow.AddDays(7) : null;
        user.TokenVersion++;
        user.UpdatedAt = DateTimeOffset.UtcNow;
    }

    public static string GenerateTemporaryPassword()
    {
        const string chars = "ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnopqrstuvwxyz23456789!@#$%";
        return new string(Enumerable.Range(0, 16).Select(_ => chars[RandomNumberGenerator.GetInt32(chars.Length)]).ToArray());
    }
}

public static class PasswordPolicy
{
    private static readonly HashSet<string> Common = new(StringComparer.OrdinalIgnoreCase)
    {
        "password", "password1", "password123", "12345678", "123456789", "1234567890",
        "qwerty123", "qwertyuiop", "admin123", "administrator", "letmein", "welcome123",
        "iloveyou", "abc12345", "11111111", "00000000", "daypay123", "password@123"
    };

    public static void Validate(string password, string? username)
    {
        ApiSupport.Require(password.Length is >= 8 and <= 128, 400, "Password must be 8–128 characters.");
        ApiSupport.Require(!string.Equals(password, username, StringComparison.OrdinalIgnoreCase), 400, "Password must differ from username.");
        ApiSupport.Require(!Common.Contains(password), 400, "Password is too common.");
    }

    public static string Username(string? value)
    {
        var username = value?.Trim().ToLowerInvariant();
        ApiSupport.Require(!string.IsNullOrWhiteSpace(username) && username.Length <= 50 && !username.Any(char.IsWhiteSpace), 400, "Invalid username.");
        return username!;
    }
}
