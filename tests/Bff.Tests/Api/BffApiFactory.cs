using Bff.Tests.Support;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using NSubstitute;
using StockFlow.Bff.Clients;

namespace Bff.Tests.Api;

public class BffApiFactory : WebApplicationFactory<Program>
{
    public IInventoryClient Inventory { get; } = Substitute.For<IInventoryClient>();

    public IPaymentClient Payment { get; } = Substitute.For<IPaymentClient>();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("Cognito:Region", "test-region");
        builder.UseSetting("Cognito:UserPoolId", "test-pool");
        builder.UseSetting("Cognito:ClientId", CognitoTestTokens.ClientId);
        builder.UseSetting("Internal:SigningKey", "internal-test-signing-key-0123456789-abc");

        builder.ConfigureServices(services =>
        {
            // Trust the local test key instead of fetching Cognito's JWKS over the network.
            services.PostConfigure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, options =>
            {
                options.Configuration = new OpenIdConnectConfiguration { Issuer = CognitoTestTokens.Issuer };
                options.TokenValidationParameters.IssuerSigningKey = CognitoTestTokens.Key;
            });

            services.RemoveAll<IInventoryClient>();
            services.RemoveAll<IPaymentClient>();
            services.AddSingleton(Inventory);
            services.AddSingleton(Payment);
        });
    }

    public HttpClient CreateClientFor(params string[] groups)
    {
        var client = CreateClient();
        if (groups.Length > 0)
        {
            client.DefaultRequestHeaders.Authorization = new("Bearer", CognitoTestTokens.Create(groups));
        }

        return client;
    }
}
