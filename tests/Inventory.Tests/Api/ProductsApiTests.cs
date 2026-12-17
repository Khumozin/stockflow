using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using NSubstitute;
using NSubstitute.ClearExtensions;
using StockFlow.Inventory.Application.Exceptions;
using StockFlow.Inventory.Application.DTOs;
using StockFlow.Inventory.Domain.Entities;

namespace Inventory.Tests.Api;

public class ProductsApiTests : IClassFixture<InventoryApiFactory>
{
    private readonly InventoryApiFactory _factory;

    public ProductsApiTests(InventoryApiFactory factory)
    {
        _factory = factory;
        _factory.Products.ClearSubstitute();
        _factory.Suppliers.ClearSubstitute();
    }

    private static CreateProductDTO ValidCreate(Guid supplierId) => new()
    {
        Name = "Widget",
        Sku = "WID-1",
        UnitPrice = 10,
        Quantity = 3,
        ReorderLevel = 1,
        SupplierId = supplierId,
    };

    [Fact]
    public async Task GetProducts_StaffToken_ReturnsProducts()
    {
        _factory.Products.GetAllAsync(Arg.Any<CancellationToken>())
            .Returns(new[] { new Product { Id = Guid.NewGuid(), Name = "Widget", Sku = "W" } });

        var response = await _factory.CreateClientFor("Staff").GetAsync("/api/products");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var products = await response.Content.ReadFromJsonAsync<List<ProductDTO>>();
        Assert.Equal("Widget", Assert.Single(products!).Name);
    }

    [Fact]
    public async Task PostProduct_StaffToken_Returns403()
    {
        var response = await _factory.CreateClientFor("Staff").PostAsJsonAsync("/api/products", ValidCreate(Guid.NewGuid()));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        await _factory.Products.DidNotReceive().AddAsync(Arg.Any<Product>(), Arg.Any<StockMovement?>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task PostProduct_AdminToken_Returns201AndRecordsInitialMovementForTheCaller()
    {
        var supplierId = Guid.NewGuid();
        _factory.Suppliers.GetByIdAsync(supplierId, Arg.Any<CancellationToken>()).Returns(new Supplier { Id = supplierId });

        var response = await _factory.CreateClientFor("Admin").PostAsJsonAsync("/api/products", ValidCreate(supplierId));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        await _factory.Products.Received(1).AddAsync(
            Arg.Any<Product>(),
            Arg.Is<StockMovement?>(m => m != null && m.CreatedBy == "user-1"),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task PostProduct_DuplicateSku_Returns409WithErrorEnvelope()
    {
        var supplierId = Guid.NewGuid();
        _factory.Suppliers.GetByIdAsync(supplierId, Arg.Any<CancellationToken>()).Returns(new Supplier { Id = supplierId });
        _factory.Products.AddAsync(Arg.Any<Product>(), Arg.Any<StockMovement?>(), Arg.Any<CancellationToken>())
            .Returns<Task>(_ => throw new ConflictException("A product with SKU 'WID-1' already exists."));

        var response = await _factory.CreateClientFor("Admin").PostAsJsonAsync("/api/products", ValidCreate(supplierId));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("ConflictException", body.GetProperty("errorType").GetString());
    }

    [Fact]
    public async Task DeleteSupplier_SupplierHasProducts_Returns409()
    {
        _factory.Products.AnyForSupplierAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns(true);

        var response = await _factory.CreateClientFor("Admin").DeleteAsync($"/api/suppliers/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }
}
