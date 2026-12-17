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

    public IProductRepository Products { get; } = Substitute.For<IProductRepository>();

    public IStockMovementRepository Movements { get; } = Substitute.For<IStockMovementRepository>();

    public IImageStorage Images { get; } = Substitute.For<IImageStorage>();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("Internal:SigningKey", TestTokens.SigningKey);
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<ISupplierRepository>();
            services.AddSingleton(Suppliers);
            services.RemoveAll<IProductRepository>();
            services.AddSingleton(Products);
            services.RemoveAll<IStockMovementRepository>();
            services.AddSingleton(Movements);
            services.RemoveAll<IImageStorage>();
            services.AddSingleton(Images);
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
