using System.Net;
using System.Net.Http.Json;
using NSubstitute;
using NSubstitute.ClearExtensions;
using StockFlow.Bff.Models;

namespace Bff.Tests.Api;

public class StockEndpointTests : IClassFixture<BffApiFactory>
{
    private readonly BffApiFactory _factory;

    public StockEndpointTests(BffApiFactory factory)
    {
        _factory = factory;
        _factory.Inventory.ClearSubstitute();
    }

    [Fact]
    public async Task PostAdjustment_StaffToken_ForwardsToInventory()
    {
        var id = Guid.NewGuid();
        _factory.Inventory.AdjustStockAsync(id, Arg.Any<StockAdjustmentRequest>(), Arg.Any<CancellationToken>())
            .Returns(new InventoryStockMovement { ProductId = id, Type = "Decrease", QuantityAfter = 3 });

        var response = await _factory.CreateClientFor("Staff")
            .PostAsJsonAsync($"/api/products/{id}/stock-adjustments", new { type = "Decrease", quantity = 2, reason = "Sold" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        await _factory.Inventory.Received(1).AdjustStockAsync(
            id,
            Arg.Is<StockAdjustmentRequest>(r => r.Type == "Decrease" && r.Quantity == 2 && r.Reason == "Sold"),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task PostAdjustment_InvalidBody_Returns400AndDoesNotCallDownstream()
    {
        var response = await _factory.CreateClientFor("Admin")
            .PostAsJsonAsync($"/api/products/{Guid.NewGuid()}/stock-adjustments", new { type = "Sideways", quantity = 0, reason = "" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("Type must be Increase or Decrease.", body);
        Assert.Contains("Quantity must be between", body);
        Assert.Contains("Reason is required.", body);
        await _factory.Inventory.DidNotReceiveWithAnyArgs().AdjustStockAsync(default, default!, default);
    }

    [Fact]
    public async Task PostAdjustment_NoToken_Returns401()
    {
        var response = await _factory.CreateClientFor()
            .PostAsJsonAsync($"/api/products/{Guid.NewGuid()}/stock-adjustments", new { type = "Decrease", quantity = 1, reason = "x" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetMovements_StaffToken_AddsProductNameAndSku()
    {
        var known = Guid.NewGuid();
        _factory.Inventory.GetStockMovementsAsync(null, 200, Arg.Any<CancellationToken>()).Returns(
        [
            new InventoryStockMovement { Id = Guid.NewGuid(), ProductId = known, Type = "Increase" },
            new InventoryStockMovement { Id = Guid.NewGuid(), ProductId = Guid.NewGuid(), Type = "Decrease" },
        ]);
        _factory.Inventory.GetProductsAsync(Arg.Any<CancellationToken>())
            .Returns([new InventoryProduct { Id = known, Name = "Widget", Sku = "W-1" }]);

        var response = await _factory.CreateClientFor("Staff").GetAsync("/api/stock-movements");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var movements = await response.Content.ReadFromJsonAsync<List<StockMovementResponse>>();
        Assert.Equal(("Widget", "W-1"), (movements![0].ProductName, movements[0].Sku));
        Assert.Equal("Deleted product", movements[1].ProductName);
    }

    [Fact]
    public async Task GetMovements_WithProductId_PassesFilterAndLimit()
    {
        var id = Guid.NewGuid();
        _factory.Inventory.GetStockMovementsAsync(id, 10, Arg.Any<CancellationToken>()).Returns([]);
        _factory.Inventory.GetProductsAsync(Arg.Any<CancellationToken>()).Returns([]);

        var response = await _factory.CreateClientFor("Staff").GetAsync($"/api/stock-movements?productId={id}&limit=10");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        await _factory.Inventory.Received(1).GetStockMovementsAsync(id, 10, Arg.Any<CancellationToken>());
    }
}
