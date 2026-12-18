using System.Net;
using System.Net.Http.Json;
using NSubstitute;
using NSubstitute.ClearExtensions;
using StockFlow.Bff.Models;

namespace Bff.Tests.Api;

public class DashboardEndpointTests : IClassFixture<BffApiFactory>
{
    private readonly BffApiFactory _factory;
    private readonly Guid _supplierId = Guid.NewGuid();
    private readonly Guid _widgetId = Guid.NewGuid();

    public DashboardEndpointTests(BffApiFactory factory)
    {
        _factory = factory;
        _factory.Inventory.ClearSubstitute();
        _factory.Payment.ClearSubstitute();

        _factory.Inventory.GetProductsAsync(Arg.Any<CancellationToken>()).Returns(
        [
            new InventoryProduct { Id = _widgetId, Name = "Widget", Sku = "W-1", UnitPrice = 10m, Quantity = 3, ReorderLevel = 5, SupplierId = _supplierId },
            new InventoryProduct { Id = Guid.NewGuid(), Name = "Gadget", Sku = "G-1", UnitPrice = 2.5m, Quantity = 100, ReorderLevel = 5, SupplierId = _supplierId },
            new InventoryProduct { Id = Guid.NewGuid(), Name = "Gizmo", Sku = "Z-1", UnitPrice = 7m, Quantity = 0, ReorderLevel = 2, SupplierId = Guid.NewGuid() },
        ]);
        _factory.Inventory.GetSuppliersAsync(Arg.Any<CancellationToken>()).Returns(
        [
            new SupplierResponse { Id = _supplierId, Name = "Acme" },
            new SupplierResponse { Id = Guid.NewGuid(), Name = "Other" },
        ]);
        _factory.Inventory.GetStockMovementsAsync(null, 5, Arg.Any<CancellationToken>())
            .Returns([new InventoryStockMovement { Id = Guid.NewGuid(), ProductId = _widgetId, Type = "Decrease", Quantity = 2 }]);
        _factory.Payment.GetPaymentsAsync(Arg.Any<CancellationToken>()).Returns(
            Enumerable.Range(1, 8).Select(i => new PaymentResponse { Id = Guid.NewGuid(), InvoiceReference = $"INV-{i}" }).ToList());
    }

    [Fact]
    public async Task GetDashboard_Admin_ReturnsTotalsStockValueLowStockAndRecentActivity()
    {
        var response = await _factory.CreateClientFor("Admin").GetAsync("/api/dashboard");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var dashboard = (await response.Content.ReadFromJsonAsync<DashboardResponse>())!;
        Assert.Equal(3, dashboard.TotalProducts);
        Assert.Equal(2, dashboard.TotalSuppliers);
        Assert.Equal(280m, dashboard.TotalStockValue); // 10*3 + 2.5*100 + 7*0
        Assert.Equal(2, dashboard.LowStockCount);
        Assert.Equal(["Gizmo", "Widget"], dashboard.LowStockProducts.Select(p => p.Name));
        Assert.Equal("Acme", dashboard.LowStockProducts.Single(p => p.Name == "Widget").SupplierName);
        Assert.Equal("Unknown supplier", dashboard.LowStockProducts.Single(p => p.Name == "Gizmo").SupplierName);
        Assert.Equal("Widget", Assert.Single(dashboard.RecentMovements).ProductName);
        Assert.Equal(5, dashboard.RecentPayments!.Count);
    }

    [Fact]
    public async Task GetDashboard_Staff_GetsNoPaymentsAndNeverCallsPaymentService()
    {
        var response = await _factory.CreateClientFor("Staff").GetAsync("/api/dashboard");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Null((await response.Content.ReadFromJsonAsync<DashboardResponse>())!.RecentPayments);
        await _factory.Payment.DidNotReceiveWithAnyArgs().GetPaymentsAsync(default);
    }

    [Fact]
    public async Task GetDashboard_NoToken_Returns401()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await _factory.CreateClientFor().GetAsync("/api/dashboard")).StatusCode);
    }

    [Fact]
    public async Task GetDashboard_NoProducts_ReturnsZeros()
    {
        _factory.Inventory.GetProductsAsync(Arg.Any<CancellationToken>()).Returns([]);

        var dashboard = (await (await _factory.CreateClientFor("Staff").GetAsync("/api/dashboard")).Content.ReadFromJsonAsync<DashboardResponse>())!;

        Assert.Equal((0, 0m, 0), (dashboard.TotalProducts, dashboard.TotalStockValue, dashboard.LowStockCount));
    }
}
