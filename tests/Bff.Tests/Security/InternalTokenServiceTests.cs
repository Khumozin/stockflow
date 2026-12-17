using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.Extensions.Configuration;
using StockFlow.Bff.Security;

namespace Bff.Tests.Security;

public class InternalTokenServiceTests
{
    private static InternalTokenService CreateService() => new(
        new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Internal:SigningKey"] = "unit-test-signing-key-0123456789-abcdef" })
            .Build());

    private static JwtSecurityToken Read(string token) => new JwtSecurityTokenHandler().ReadJwtToken(token);

    [Fact]
    public void CreateToken_CognitoUser_CopiesSubUsernameAndGroups()
    {
        var user = new ClaimsPrincipal(new ClaimsIdentity(
        [
            new Claim("sub", "user-1"),
            new Claim("username", "thandi"),
            new Claim("cognito:groups", "Admin"),
        ]));

        var token = Read(CreateService().CreateToken(user, "stockflow-inventory"));

        Assert.Equal("user-1", token.Subject);
        Assert.Equal("thandi", token.Claims.Single(c => c.Type == "name").Value);
        Assert.Equal("Admin", token.Claims.Single(c => c.Type == "role").Value);
        Assert.Contains("stockflow-inventory", token.Audiences);
    }

    [Fact]
    public void CreateToken_NoUsername_OmitsNameClaim()
    {
        var user = new ClaimsPrincipal(new ClaimsIdentity([new Claim("sub", "user-1")]));

        var token = Read(CreateService().CreateToken(user, "stockflow-inventory"));

        Assert.DoesNotContain(token.Claims, c => c.Type == "name");
    }

    [Fact]
    public void Constructor_ShortKey_Throws()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Internal:SigningKey"] = "short" })
            .Build();

        Assert.Throws<InvalidOperationException>(() => new InternalTokenService(config));
    }
}
