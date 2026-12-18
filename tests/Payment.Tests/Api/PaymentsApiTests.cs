using System.Net;
using System.Net.Http.Json;
using NSubstitute;
using NSubstitute.ClearExtensions;
using StockFlow.Payment.Application.Contracts.Infrastructure;
using StockFlow.Payment.Application.DTOs;
using StockFlow.Payment.Domain.Entities;

namespace Payment.Tests.Api;

public class PaymentsApiTests : IClassFixture<PaymentApiFactory>
{
    private readonly PaymentApiFactory _factory;

    public PaymentsApiTests(PaymentApiFactory factory)
    {
        _factory = factory;
        _factory.Payments.ClearSubstitute();
        _factory.Provider.ClearSubstitute();
        _factory.Provider.Name.Returns("Mock");
    }

    private static object ValidBody() => new
    {
        supplierId = Guid.NewGuid(),
        supplierName = "Acme",
        invoiceReference = "INV-1",
        amount = 100,
    };

    [Fact]
    public async Task PostPayment_Admin_Returns201WithPendingPayment()
    {
        _factory.Provider.InitiateAsync(Arg.Any<PaymentInitiation>(), Arg.Any<CancellationToken>())
            .Returns(new InitiatedPayment("ref-1", null));

        var response = await _factory.CreateClientFor("Admin").PostAsJsonAsync("/api/payments", ValidBody());

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var payment = await response.Content.ReadFromJsonAsync<PaymentDTO>();
        Assert.Equal("PENDING", payment!.Status);
    }

    [Fact]
    public async Task PostPayment_Staff_Returns403()
    {
        var response = await _factory.CreateClientFor("Staff").PostAsJsonAsync("/api/payments", ValidBody());

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task GetPayments_NoToken_Returns401()
    {
        var response = await _factory.CreateClientFor().GetAsync("/api/payments");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task PostPayment_InvalidAmount_Returns400WithEnvelope()
    {
        var response = await _factory.CreateClientFor("Admin").PostAsJsonAsync(
            "/api/payments",
            new { supplierId = Guid.NewGuid(), supplierName = "Acme", invoiceReference = "INV-1", amount = 0 });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("Amount must be greater than zero.", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task GetPayment_Unknown_Returns404()
    {
        var response = await _factory.CreateClientFor("Admin").GetAsync($"/api/payments/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task RefreshPayment_ProviderReportsSuccess_ReturnsSettledPayment()
    {
        var id = Guid.NewGuid();
        var pending = new SupplierPayment { Id = id, Status = PaymentStatus.Pending, ProviderReference = "ref-1" };
        var settled = new SupplierPayment { Id = id, Status = PaymentStatus.Succeeded, ProviderReference = "ref-1" };
        _factory.Payments.GetByIdAsync(id, Arg.Any<CancellationToken>()).Returns(pending, settled);
        _factory.Provider.GetStateAsync("ref-1", Arg.Any<CancellationToken>()).Returns(new ProviderPaymentState(PaymentStatus.Succeeded, null));
        _factory.Payments.TryCompleteAsync(id, PaymentStatus.Succeeded, null, Arg.Any<DateTime>(), Arg.Any<CancellationToken>()).Returns(true);

        var response = await _factory.CreateClientFor("Admin").PostAsync($"/api/payments/{id}/refresh", null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("SUCCEEDED", (await response.Content.ReadFromJsonAsync<PaymentDTO>())!.Status);
    }
}
