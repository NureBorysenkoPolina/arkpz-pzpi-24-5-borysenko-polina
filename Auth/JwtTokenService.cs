using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Clinic.Api.Data.Entities;
using Microsoft.IdentityModel.Tokens;

namespace Clinic.Api.Auth;

public sealed class JwtTokenService(IConfiguration configuration)
{
    private readonly string _issuer = configuration["Jwt:Issuer"] ?? "Clinic.Api";
    private readonly string _audience = configuration["Jwt:Audience"] ?? "Clinic.Api.Client";
    private readonly SymmetricSecurityKey _key = new(GetSigningKey(configuration));

    public (string Token, DateTime ExpiresAt) CreateToken(AppUser user, IReadOnlyCollection<string> roles)
    {
        var now = DateTime.UtcNow;
        var expiresAt = now.AddHours(1);
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.DisplayName),
            new(ClaimTypes.Email, user.Email),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };
        claims.AddRange(roles.Select(role => new Claim(ClaimTypes.Role, role)));

        var credentials = new SigningCredentials(_key, SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(_issuer, _audience, claims, now, expiresAt, credentials);
        return (new JwtSecurityTokenHandler().WriteToken(token), expiresAt);
    }

    public TokenValidationParameters CreateValidationParameters() => new()
    {
        ValidateIssuer = true,
        ValidIssuer = _issuer,
        ValidateAudience = true,
        ValidAudience = _audience,
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = _key,
        ValidateLifetime = true,
        ClockSkew = TimeSpan.FromSeconds(30),
        NameClaimType = ClaimTypes.Name,
        RoleClaimType = ClaimTypes.Role
    };

    private static byte[] GetSigningKey(IConfiguration configuration)
    {
        var configuredKey = configuration["Jwt:SigningKey"]
            ?? throw new InvalidOperationException("Configuration 'Jwt:SigningKey' is required.");
        var bytes = System.Text.Encoding.UTF8.GetBytes(configuredKey);
        if (bytes.Length < 32)
            throw new InvalidOperationException("Configuration 'Jwt:SigningKey' must be at least 32 bytes.");
        return bytes;
    }
}
