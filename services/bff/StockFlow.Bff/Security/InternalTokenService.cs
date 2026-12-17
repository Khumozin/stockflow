using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace StockFlow.Bff.Security;

public interface IInternalTokenService
{
    string CreateToken(ClaimsPrincipal user, string audience);
}

/// <summary>Mints short-lived HS256 tokens that downstream services trust instead of the Cognito token.</summary>
public class InternalTokenService : IInternalTokenService
{
    public const string Issuer = "stockflow-bff";
    private static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(2);

    private readonly SigningCredentials _credentials;

    public InternalTokenService(IConfiguration configuration)
    {
        var key = configuration["Internal:SigningKey"];
        if (string.IsNullOrWhiteSpace(key) || key.Length < 32)
        {
            throw new InvalidOperationException("Internal:SigningKey must be configured with at least 32 characters.");
        }

        _credentials = new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)), SecurityAlgorithms.HmacSha256);
    }

    public string CreateToken(ClaimsPrincipal user, string audience)
    {
        var claims = new List<Claim>
        {
            new("sub", user.FindFirst("sub")?.Value ?? string.Empty),
        };
        claims.AddRange(user.FindAll("cognito:groups").Select(g => new Claim("role", g.Value)));

        var token = new JwtSecurityToken(
            issuer: Issuer,
            audience: audience,
            claims: claims,
            expires: DateTime.UtcNow.Add(Lifetime),
            signingCredentials: _credentials);
        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
