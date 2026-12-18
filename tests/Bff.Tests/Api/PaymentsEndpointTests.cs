using System.Net;
using System.Net.Http.Json;
using NSubstitute;
using NSubstitute.ClearExtensions;
using StockFlow.Bff.Models;

namespace Bff.Tests.Api;

public class PaymentsEndpointTests : IClassFixture<BffApiFactory>
{
    private readonly BffApiFactory _factory;

    public PaymentsEndpointTests(BffApiFactory factory)
    {
        _factory = factory;
        _factory.Inventory.ClearSubstitute();
        _factory.Payment.ClearSubstitute();
    }

    [Fact]
    public async Task PostPayment_Admin_UsesTheSuppliersRealNameNotOneFromTheBrowser()
    {
        var supplierId = Guid.NewGuid();
        _factory.Inventory.GetSupplierAsync(supplierId, Arg.Any<CancellationToken>()).Returns(new SupplierResponse { Id = supplierId, Name = "Acme" });
        _factory.Payment.InitiatePaymentAsync(Arg.Any<InitiatePaymentBody>(), Arg.Any<CancellationToken>())
            .Returns(new PaymentResponse { Id = Guid.NewGuid(), Status = "PENDING" });

        var response = await _factory.CreateClientFor("Admin").PostAsJsonAsync(
            "/api/payments",
            new { supplierId, invoiceReference = "INV-1", amount = 100.5, supplierName = "Evil Corp" });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        await _factory.Payment.Received(1).InitiatePaymentAsync(
            Arg.Is<InitiatePaymentBody>(b => b.SupplierName == "Acme" && b.SupplierId == supplierId && b.Amount == 100.5m && b.InvoiceReference == "INV-1"),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task PostPayment_InvalidBody_Returns400ListingProblemsAndDoesNotCallDownstream()
    {
        var response = await _factory.CreateClientFor("Admin")
            .PostAsJsonAsync("/api/payments", new { invoiceReference = "", amount = 0 });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("Supplier is required.", body);
        Assert.Contains("Invoice reference is required.", body);
        Assert.Contains("Amount must be between", body);
        await _factory.Payment.DidNotReceiveWithAnyArgs().InitiatePaymentAsync(default!, default);
    }

    [Theory]
    [InlineData("Staff")]
    public async Task Payments_StaffToken_Returns403ForEveryEndpoint(string role)
    {
        var client = _factory.CreateClientFor(role);

        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/payments")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsJsonAsync("/api/payments", new { })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsync($"/api/payments/{Guid.NewGuid()}/refresh", null)).StatusCode);
    }

    [Fact]
    public async Task GetPayments_NoToken_Returns401()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await _factory.CreateClientFor().GetAsync("/api/payments")).StatusCode);
    }

    [Fact]
    public async Task GetPayments_Admin_ReturnsPaymentsFromPaymentService()
    {
        _factory.Payment.GetPaymentsAsync(Arg.Any<CancellationToken>()).Returns([new PaymentResponse { Id = Guid.NewGuid(), InvoiceReference = "INV-1" }]);

        var response = await _factory.CreateClientFor("Admin").GetAsync("/api/payments");

        Assert.Equal("INV-1", Assert.Single((await response.Content.ReadFromJsonAsync<List<PaymentResponse>>())!).InvoiceReference);
    }

    [Fact]
    public async Task RefreshPayment_Admin_ForwardsToPaymentService()
    {
        var id = Guid.NewGuid();
        _factory.Payment.RefreshPaymentAsync(id, Arg.Any<CancellationToken>()).Returns(new PaymentResponse { Id = id, Status = "SUCCEEDED" });

        var response = await _factory.CreateClientFor("Admin").PostAsync($"/api/payments/{id}/refresh", null);

        Assert.Equal("SUCCEEDED", (await response.Content.ReadFromJsonAsync<PaymentResponse>())!.Status);
    }
}
