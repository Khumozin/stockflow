using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using NSubstitute;
using StockFlow.Inventory.Application.Contracts.Infrastructure;
using Inventory.Tests.Support;

namespace Inventory.Tests.Api;

public class InventoryApiFactory : WebApplicationFactory<Program>
{
    public ISupplierRepository Suppliers { get; } = Substitute.For<ISupplierRepository>();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("Internal:SigningKey", TestTokens.SigningKey);
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<ISupplierRepository>();
            services.AddSingleton(Suppliers);
        });
    }

    public HttpClient CreateClientFor(params string[] roles)
    {
        var client = CreateClient();
        if (roles.Length > 0)
        {
            client.DefaultRequestHeaders.Authorization =
                new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", TestTokens.Create(roles));
        }

        return client;
    }
}
