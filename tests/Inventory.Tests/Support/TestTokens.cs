using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace Inventory.Tests.Support;

public static class TestTokens
{
    public const string SigningKey = "test-signing-key-for-inventory-tests-0123456789";

    public static string Create(
        string[] roles,
        string audience = "stockflow-inventory",
        string issuer = "stockflow-bff",
        string? signingKey = null,
        TimeSpan? lifetime = null)
    {
        var credentials = new SigningCredentials(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey ?? SigningKey)),
            SecurityAlgorithms.HmacSha256);
        var claims = new List<Claim> { new("sub", "user-1") };
        claims.AddRange(roles.Select(r => new Claim("role", r)));

        var now = DateTime.UtcNow;
        var life = lifetime ?? TimeSpan.FromMinutes(2);
        var token = new JwtSecurityToken(
            issuer,
            audience,
            claims,
            notBefore: now.Add(life < TimeSpan.Zero ? life - TimeSpan.FromMinutes(1) : TimeSpan.Zero),
            expires: now.Add(life),
            signingCredentials: credentials);
        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
