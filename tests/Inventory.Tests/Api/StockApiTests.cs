using System.Net;
using System.Net.Http.Json;
using NSubstitute;
using NSubstitute.ClearExtensions;
using StockFlow.Inventory.Application.Contracts.Infrastructure;
using StockFlow.Inventory.Application.DTOs;
using StockFlow.Inventory.Domain.Entities;

namespace Inventory.Tests.Api;

public class StockApiTests : IClassFixture<InventoryApiFactory>
{
    private readonly InventoryApiFactory _factory;

    public StockApiTests(InventoryApiFactory factory)
    {
        _factory = factory;
        _factory.Products.ClearSubstitute();
        _factory.Movements.ClearSubstitute();
    }

    [Fact]
    public async Task PostAdjustment_StaffDecrease_Returns200()
    {
        var id = Guid.NewGuid();
        _factory.Products.GetByIdAsync(id, Arg.Any<CancellationToken>()).Returns(new Product { Id = id, Quantity = 5 });

        var response = await _factory.CreateClientFor("Staff")
            .PostAsJsonAsync($"/api/products/{id}/stock-adjustments", new { type = "Decrease", quantity = 2, reason = "Sold" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var movement = await response.Content.ReadFromJsonAsync<StockMovementDTO>();
        Assert.Equal(3, movement!.QuantityAfter);
    }

    [Fact]
    public async Task PostAdjustment_StaffIncrease_Returns403WithEnvelope()
    {
        var id = Guid.NewGuid();
        _factory.Products.GetByIdAsync(id, Arg.Any<CancellationToken>()).Returns(new Product { Id = id, Quantity = 5 });

        var response = await _factory.CreateClientFor("Staff")
            .PostAsJsonAsync($"/api/products/{id}/stock-adjustments", new { type = "Increase", quantity = 2, reason = "Found" });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Contains("ForbiddenException", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task PostAdjustment_InvalidBody_Returns400()
    {
        var id = Guid.NewGuid();

        var response = await _factory.CreateClientFor("Admin")
            .PostAsJsonAsync($"/api/products/{id}/stock-adjustments", new { type = "Increase", quantity = 0, reason = "" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task PostAdjustment_NoToken_Returns401()
    {
        var response = await _factory.CreateClientFor()
            .PostAsJsonAsync($"/api/products/{Guid.NewGuid()}/stock-adjustments", new { type = "Decrease", quantity = 1, reason = "x" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetMovements_StaffToken_ReturnsMovements()
    {
        _factory.Movements.GetRecentAsync(200, Arg.Any<CancellationToken>())
            .Returns(new[] { new StockMovement { Id = Guid.NewGuid(), Type = StockMovementType.Increase, Quantity = 4 } });

        var response = await _factory.CreateClientFor("Staff").GetAsync("/api/stock-movements");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Single((await response.Content.ReadFromJsonAsync<List<StockMovementDTO>>())!);
    }
}
