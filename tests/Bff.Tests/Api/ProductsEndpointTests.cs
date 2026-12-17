using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using NSubstitute;
using NSubstitute.ClearExtensions;
using StockFlow.Bff.Models;

namespace Bff.Tests.Api;

public class ProductsEndpointTests : IClassFixture<BffApiFactory>
{
    private readonly BffApiFactory _factory;

    public ProductsEndpointTests(BffApiFactory factory)
    {
        _factory = factory;
        _factory.Inventory.ClearSubstitute();
    }

    [Fact]
    public async Task GetProducts_StaffToken_AddsSupplierNamesFromInventory()
    {
        var supplierId = Guid.NewGuid();
        _factory.Inventory.GetProductsAsync(Arg.Any<CancellationToken>()).Returns(
        [
            new InventoryProduct { Id = Guid.NewGuid(), Name = "Widget", SupplierId = supplierId },
            new InventoryProduct { Id = Guid.NewGuid(), Name = "Orphan", SupplierId = Guid.NewGuid() },
        ]);
        _factory.Inventory.GetSuppliersAsync(Arg.Any<CancellationToken>())
            .Returns([new SupplierResponse { Id = supplierId, Name = "Acme" }]);

        var response = await _factory.CreateClientFor("Staff").GetAsync("/api/products");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var products = await response.Content.ReadFromJsonAsync<List<ProductResponse>>();
        Assert.Equal("Acme", products!.Single(p => p.Name == "Widget").SupplierName);
        Assert.Equal("Unknown supplier", products!.Single(p => p.Name == "Orphan").SupplierName);
    }

    [Fact]
    public async Task GetProducts_NoToken_Returns401()
    {
        var response = await _factory.CreateClientFor().GetAsync("/api/products");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task PostProduct_StaffToken_Returns403()
    {
        var response = await _factory.CreateClientFor("Staff").PostAsJsonAsync("/api/products", new { name = "x" });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task PostProduct_InvalidBody_Returns400ListingEveryProblemAndDoesNotCallDownstream()
    {
        var body = new { name = "", sku = "bad sku", unitPrice = -5, quantity = -1, reorderLevel = -1 };

        var response = await _factory.CreateClientFor("Admin").PostAsJsonAsync("/api/products", body);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        var errors = json.GetProperty("errors").EnumerateArray().Select(e => e.GetString()).ToList();
        Assert.Contains("Name is required.", errors);
        Assert.Contains("SKU may only contain letters, numbers, dots, dashes and underscores.", errors);
        Assert.Contains("Unit Price must be between 0 and 10000000.", errors);
        Assert.Contains("Supplier is required.", errors);
        await _factory.Inventory.DidNotReceive().CreateProductAsync(Arg.Any<CreateProductRequest>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task PostProduct_DownstreamConflict_PassesThrough409()
    {
        const string downstream = """{"errorType":"ConflictException","errorMessage":"A product with SKU 'W' already exists.","errors":[]}""";
        _factory.Inventory.CreateProductAsync(Arg.Any<CreateProductRequest>(), Arg.Any<CancellationToken>())
            .Returns<StockFlow.Bff.Models.CommandResponse>(_ => throw new StockFlow.Bff.Clients.DownstreamException(HttpStatusCode.Conflict, downstream));
        var body = new { name = "W", sku = "W", unitPrice = 1, quantity = 0, reorderLevel = 0, supplierId = Guid.NewGuid() };

        var response = await _factory.CreateClientFor("Admin").PostAsJsonAsync("/api/products", body);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal(downstream, await response.Content.ReadAsStringAsync());
    }
}
