using System.Net;
using System.Text;
using NSubstitute;
using NSubstitute.ClearExtensions;
using StockFlow.Payment.Application.Contracts.Infrastructure;
using StockFlow.Payment.Domain.Entities;

namespace Payment.Tests.Api;

public class WebhooksApiTests : IClassFixture<PaymentApiFactory>
{
    private readonly PaymentApiFactory _factory;

    public WebhooksApiTests(PaymentApiFactory factory)
    {
        _factory = factory;
        _factory.Payments.ClearSubstitute();
        _factory.Provider.ClearSubstitute();
    }

    private static StringContent Body(string json) => new(json, Encoding.UTF8, "application/json");

    [Fact]
    public async Task StitchWebhook_BadSignature_Returns400WithoutAnyToken()
    {
        _factory.Provider.VerifyWebhook(Arg.Any<string>(), Arg.Any<IReadOnlyDictionary<string, string>>()).Returns((VerifiedWebhook?)null);

        var response = await _factory.CreateClientFor().PostAsync("/webhooks/stitch", Body("{}"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("Webhook signature is invalid.", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task StitchWebhook_ValidSignature_PassesRawBodyAndHeadersToTheProviderAndReturns200()
    {
        var payment = new SupplierPayment { Id = Guid.NewGuid(), Status = PaymentStatus.Pending, ProviderReference = "ref-1" };
        _factory.Provider.VerifyWebhook(Arg.Any<string>(), Arg.Any<IReadOnlyDictionary<string, string>>()).Returns(new VerifiedWebhook("evt", "ref-1"));
        _factory.Payments.GetByProviderReferenceAsync("ref-1", Arg.Any<CancellationToken>()).Returns(payment);
        _factory.Provider.GetStateAsync("ref-1", Arg.Any<CancellationToken>()).Returns(new ProviderPaymentState(PaymentStatus.Pending, null));
        var request = new HttpRequestMessage(HttpMethod.Post, "/webhooks/stitch") { Content = Body("{\"data\":{\"id\":\"ref-1\"}}") };
        request.Headers.Add("svix-id", "msg_1");

        var response = await _factory.CreateClientFor().SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        _factory.Provider.Received(1).VerifyWebhook(
            "{\"data\":{\"id\":\"ref-1\"}}",
            Arg.Is<IReadOnlyDictionary<string, string>>(h => h["svix-id"] == "msg_1"));
    }
}
