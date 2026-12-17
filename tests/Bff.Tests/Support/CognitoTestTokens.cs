using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace Bff.Tests.Support;

/// <summary>Mints tokens shaped like Cognito access tokens, signed with a local key the test host trusts.</summary>
public static class CognitoTestTokens
{
    public const string Issuer = "https://cognito-idp.test-region.amazonaws.com/test-pool";
    public const string ClientId = "test-client";
    public static readonly SymmetricSecurityKey Key =
        new(Encoding.UTF8.GetBytes("cognito-test-signing-key-0123456789-abcdef"));

    public static string Create(
        string[] groups,
        string tokenUse = "access",
        string clientId = ClientId,
        string issuer = Issuer,
        SecurityKey? key = null,
        TimeSpan? lifetime = null)
    {
        var claims = new List<Claim>
        {
            new("sub", "user-1"),
            new("token_use", tokenUse),
            new("client_id", clientId),
        };
        claims.AddRange(groups.Select(g => new Claim("cognito:groups", g)));

        var now = DateTime.UtcNow;
        var life = lifetime ?? TimeSpan.FromMinutes(30);
        var token = new JwtSecurityToken(
            issuer,
            audience: null,
            claims,
            notBefore: now.Add(life < TimeSpan.Zero ? life - TimeSpan.FromMinutes(1) : TimeSpan.Zero),
            expires: now.Add(life),
            signingCredentials: new SigningCredentials(key ?? Key, SecurityAlgorithms.HmacSha256));
        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
