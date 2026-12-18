using System.Net;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using Payment.Tests.Support;
using StockFlow.Payment.Application.Contracts.Infrastructure;
using StockFlow.Payment.Domain.Entities;
using StockFlow.Payment.Infrastructure.Providers;

namespace Payment.Tests.Providers;

/// <summary>These run against a fake HTTP handler. They prove our request/response handling, not that Stitch accepts it.</summary>
public class StitchPaymentProviderTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 18, 10, 0, 0, TimeSpan.Zero);
    private static readonly byte[] SecretBytes = Encoding.UTF8.GetBytes("a-webhook-secret-for-tests-0123456789");
    private static readonly string Secret = "whsec_" + Convert.ToBase64String(SecretBytes);

    private readonly FakeHttpHandler _handler = new();

    private StitchPaymentProvider Create() => new(
        new HttpClient(_handler),
        Options.Create(new StitchOptions
        {
            ClientId = "client",
            ClientSecret = "secret",
            WebhookSecret = Secret,
            RedirectUri = "https://stockflow.example/payments",
            Beneficiary = new StitchBeneficiary { Name = "Supplies Ltd", BankId = "fnb", AccountNumber = "123456789" },
        }),
        new FixedTimeProvider(Now));

    private static string Sign(string id, string timestamp, string body) =>
        "v1," + Convert.ToBase64String(HMACSHA256.HashData(SecretBytes, Encoding.UTF8.GetBytes($"{id}.{timestamp}.{body}")));

    private static Dictionary<string, string> SignedHeaders(string body, string id = "msg_1", DateTimeOffset? at = null)
    {
        var timestamp = (at ?? Now).ToUnixTimeSeconds().ToString();
        return new Dictionary<string, string>
        {
            ["Svix-Id"] = id,
            ["Svix-Timestamp"] = timestamp,
            ["Svix-Signature"] = Sign(id, timestamp, body),
        };
    }

    private const string Token = """{"access_token":"tok","expires_in":3600}""";

    [Fact]
    public async Task Initiate_Success_ReturnsIdAndUrlWithRedirectUriAndSendsRandAmount()
    {
        _handler.Enqueue(Token).Enqueue("""{"data":{"clientPaymentInitiationRequestCreate":{"paymentInitiationRequest":{"id":"pir_1","url":"https://secure.stitch.money/pay/abc"}}}}""");
        var id = Guid.NewGuid();

        var result = await Create().InitiateAsync(new PaymentInitiation(id, 1250.5m, "INV-1", "Acme"), default);

        Assert.Equal("pir_1", result.Reference);
        Assert.Equal("https://secure.stitch.money/pay/abc?redirect_uri=https%3A%2F%2Fstockflow.example%2Fpayments", result.RedirectUrl);
        var graphql = _handler.Requests[1].Body;
        Assert.Contains("\"quantity\":\"1250.50\"", graphql);
        Assert.Contains("\"currency\":\"ZAR\"", graphql);
        Assert.Contains(id.ToString(), graphql);
        Assert.Contains("client_paymentrequest", _handler.Requests[0].Body);
    }

    [Fact]
    public async Task Initiate_GraphQlErrorWithHttp200_ThrowsInsteadOfPretendingItWorked()
    {
        _handler.Enqueue(Token).Enqueue("""{"errors":[{"message":"bad beneficiary"}],"data":null}""");

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            Create().InitiateAsync(new PaymentInitiation(Guid.NewGuid(), 10, "INV-1", "Acme"), default));

        Assert.Contains("bad beneficiary", ex.Message);
    }

    [Fact]
    public async Task Initiate_TokenEndpointFails_ThrowsHttpRequestException()
    {
        _handler.Enqueue("{}", HttpStatusCode.Unauthorized);

        await Assert.ThrowsAsync<HttpRequestException>(() =>
            Create().InitiateAsync(new PaymentInitiation(Guid.NewGuid(), 10, "INV-1", "Acme"), default));
    }

    [Fact]
    public async Task GetState_TokenIsReusedBetweenCalls()
    {
        _handler.Enqueue(Token)
            .Enqueue("""{"data":{"node":{"state":{"__typename":"PaymentInitiationRequestPending"}}}}""")
            .Enqueue("""{"data":{"node":{"state":{"__typename":"PaymentInitiationRequestPending"}}}}""");
        var provider = Create();

        await provider.GetStateAsync("pir_1", default);
        await provider.GetStateAsync("pir_1", default);

        Assert.Equal(1, _handler.Requests.Count(r => r.Url.Contains("connect/token")));
    }

    [Theory]
    [InlineData("PaymentInitiationRequestCompleted", PaymentStatus.Succeeded)]
    [InlineData("PaymentInitiationRequestCancelled", PaymentStatus.Cancelled)]
    [InlineData("PaymentInitiationRequestExpired", PaymentStatus.Failed)]
    [InlineData("PaymentInitiationRequestPending", PaymentStatus.Pending)]
    [InlineData("SomethingNew", PaymentStatus.Pending)]
    public async Task GetState_MapsStitchStateToPaymentStatus(string typeName, PaymentStatus expected)
    {
        _handler.Enqueue(Token).Enqueue("{\"data\":{\"node\":{\"state\":{\"__typename\":\"" + typeName + "\"}}}}");

        var state = await Create().GetStateAsync("pir_1", default);

        Assert.Equal(expected, state.Status);
    }

    [Fact]
    public void VerifyWebhook_ValidSignature_ReturnsEventAndPaymentReference()
    {
        const string body = """{"type":"payment-initiation.updated","data":{"id":"pir_1"}}""";

        var result = Create().VerifyWebhook(body, SignedHeaders(body));

        Assert.Equal(new VerifiedWebhook("msg_1", "pir_1"), result);
    }

    [Fact]
    public void VerifyWebhook_BodyChangedAfterSigning_IsRejected()
    {
        const string body = """{"data":{"id":"pir_1"}}""";
        var headers = SignedHeaders(body);

        Assert.Null(Create().VerifyWebhook("""{"data":{"id":"pir_2"}}""", headers));
    }

    [Fact]
    public void VerifyWebhook_SignedWithAnotherSecret_IsRejected()
    {
        const string body = """{"data":{"id":"pir_1"}}""";
        var headers = SignedHeaders(body);
        headers["Svix-Signature"] = "v1," + Convert.ToBase64String(HMACSHA256.HashData(Encoding.UTF8.GetBytes("other"), Encoding.UTF8.GetBytes("x")));

        Assert.Null(Create().VerifyWebhook(body, headers));
    }

    [Fact]
    public void VerifyWebhook_OldTimestamp_IsRejectedAsReplay()
    {
        const string body = """{"data":{"id":"pir_1"}}""";

        Assert.Null(Create().VerifyWebhook(body, SignedHeaders(body, at: Now.AddMinutes(-10))));
    }

    [Fact]
    public void VerifyWebhook_MissingHeaders_IsRejected()
    {
        Assert.Null(Create().VerifyWebhook("""{"data":{"id":"pir_1"}}""", new Dictionary<string, string>()));
    }

    [Fact]
    public void VerifyWebhook_SeveralSignaturesWithOneValid_IsAccepted()
    {
        const string body = """{"data":{"id":"pir_1"}}""";
        var headers = SignedHeaders(body);
        headers["Svix-Signature"] = "v1,AAAA " + headers["Svix-Signature"];

        Assert.NotNull(Create().VerifyWebhook(body, headers));
    }

    [Fact]
    public void VerifyWebhook_ValidSignatureButNoPaymentId_IsRejected()
    {
        const string body = """{"data":{}}""";

        Assert.Null(Create().VerifyWebhook(body, SignedHeaders(body)));
    }
}
