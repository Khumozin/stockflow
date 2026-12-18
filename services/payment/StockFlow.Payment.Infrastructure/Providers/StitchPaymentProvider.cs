using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Options;
using StockFlow.Payment.Application.Contracts.Infrastructure;
using StockFlow.Payment.Domain.Entities;

namespace StockFlow.Payment.Infrastructure.Providers;

/// <summary>
/// Pays a supplier through Stitch Payment Initiation: create a payment request, send the payer to the
/// returned URL to approve it at their bank, then ask Stitch for the request's state.
///
/// NOT VERIFIED AGAINST A LIVE STITCH ACCOUNT. It was written without access to Stitch's documentation
/// site or sandbox credentials (see docs/payments.md). The GraphQL field names, state type names and
/// webhook payload shape below are best knowledge and are covered only by tests against a fake HTTP
/// server. Check them against https://docs.stitch.money/api before relying on this provider.
/// </summary>
public class StitchPaymentProvider : IPaymentProvider
{
    private const string Scope = "client_paymentrequest";

    private readonly HttpClient _http;
    private readonly StitchOptions _options;
    private readonly TimeProvider _timeProvider;
    private readonly SemaphoreSlim _tokenLock = new(1, 1);
    private string? _token;
    private DateTimeOffset _tokenExpires;

    public StitchPaymentProvider(HttpClient http, IOptions<StitchOptions> options, TimeProvider timeProvider)
    {
        _http = http;
        _options = options.Value;
        _timeProvider = timeProvider;
    }

    public string Name => "Stitch";

    public async Task<InitiatedPayment> InitiateAsync(PaymentInitiation initiation, CancellationToken cancellationToken)
    {
        const string mutation = """
            mutation CreatePaymentRequest(
              $amount: MoneyInput!, $payerReference: String!, $beneficiaryReference: String!,
              $externalReference: String, $beneficiary: BeneficiaryInput!) {
              clientPaymentInitiationRequestCreate(input: {
                amount: $amount, payerReference: $payerReference, beneficiaryReference: $beneficiaryReference,
                externalReference: $externalReference, beneficiary: $beneficiary }) {
                paymentInitiationRequest { id url }
              }
            }
            """;

        var beneficiary = _options.Beneficiary;
        var variables = new
        {
            amount = new { quantity = initiation.Amount.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture), currency = "ZAR" },
            payerReference = initiation.InvoiceReference,
            beneficiaryReference = initiation.InvoiceReference,
            externalReference = initiation.PaymentId.ToString(),
            beneficiary = new
            {
                bankAccount = new
                {
                    name = beneficiary.Name,
                    bankId = beneficiary.BankId,
                    accountNumber = beneficiary.AccountNumber,
                    accountType = beneficiary.AccountType,
                },
            },
        };

        var data = await QueryAsync(mutation, variables, cancellationToken);
        var request = data.GetProperty("clientPaymentInitiationRequestCreate").GetProperty("paymentInitiationRequest");
        var id = request.GetProperty("id").GetString() ?? throw new InvalidOperationException("Stitch returned no payment request id.");
        var url = request.GetProperty("url").GetString() ?? throw new InvalidOperationException("Stitch returned no payment URL.");

        // Stitch sends the payer back to redirect_uri when they finish. That return is only a prompt to re-check the payment.
        var separator = url.Contains('?') ? '&' : '?';
        var redirect = string.IsNullOrWhiteSpace(_options.RedirectUri)
            ? url
            : $"{url}{separator}redirect_uri={Uri.EscapeDataString(_options.RedirectUri)}";

        return new InitiatedPayment(id, redirect);
    }

    public async Task<ProviderPaymentState> GetStateAsync(string reference, CancellationToken cancellationToken)
    {
        const string query = """
            query PaymentRequestState($id: ID!) {
              node(id: $id) {
                ... on PaymentInitiationRequest {
                  state { __typename ... on PaymentInitiationRequestCancelled { reason } }
                }
              }
            }
            """;

        var data = await QueryAsync(query, new { id = reference }, cancellationToken);
        var state = data.GetProperty("node").GetProperty("state");
        var type = state.GetProperty("__typename").GetString() ?? string.Empty;

        return type switch
        {
            "PaymentInitiationRequestCompleted" => new ProviderPaymentState(PaymentStatus.Succeeded, null),
            "PaymentInitiationRequestCancelled" => new ProviderPaymentState(
                PaymentStatus.Cancelled,
                state.TryGetProperty("reason", out var reason) ? reason.GetString() : null),
            "PaymentInitiationRequestExpired" => new ProviderPaymentState(PaymentStatus.Failed, "The payment was not approved before it expired."),
            _ => new ProviderPaymentState(PaymentStatus.Pending, null),
        };
    }

    public VerifiedWebhook? VerifyWebhook(string rawBody, IReadOnlyDictionary<string, string> headers)
    {
        if (string.IsNullOrEmpty(_options.WebhookSecret)
            || !TryGetHeader(headers, "svix-id", out var id)
            || !TryGetHeader(headers, "svix-timestamp", out var timestamp)
            || !TryGetHeader(headers, "svix-signature", out var signature)
            || !SvixSignature.IsValid(_options.WebhookSecret, id, timestamp, signature, rawBody, _timeProvider.GetUtcNow()))
        {
            return null;
        }

        // The body only says which payment to re-check; its status claims are ignored.
        try
        {
            using var document = JsonDocument.Parse(rawBody);
            var reference = FindReference(document.RootElement);
            return reference is null ? null : new VerifiedWebhook(id, reference);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static string? FindReference(JsonElement root)
    {
        if (!root.TryGetProperty("data", out var data) || data.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        foreach (var name in new[] { "paymentInitiationRequestId", "id" })
        {
            if (data.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String)
            {
                return value.GetString();
            }
        }

        return data.TryGetProperty("paymentInitiationRequest", out var request) && request.TryGetProperty("id", out var nested)
            ? nested.GetString()
            : null;
    }

    private static bool TryGetHeader(IReadOnlyDictionary<string, string> headers, string name, out string value)
    {
        foreach (var pair in headers)
        {
            if (string.Equals(pair.Key, name, StringComparison.OrdinalIgnoreCase) && !string.IsNullOrEmpty(pair.Value))
            {
                value = pair.Value;
                return true;
            }
        }

        value = string.Empty;
        return false;
    }

    private async Task<JsonElement> QueryAsync(string query, object variables, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, _options.ApiUrl)
        {
            Content = JsonContent.Create(new { query, variables }),
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", await GetTokenAsync(cancellationToken));

        using var response = await _http.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();

        var body = await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken);
        if (body.TryGetProperty("errors", out var errors) && errors.ValueKind == JsonValueKind.Array && errors.GetArrayLength() > 0)
        {
            // GraphQL reports failures with HTTP 200. The message is logged by the caller; it is not shown to users.
            throw new InvalidOperationException($"Stitch rejected the request: {errors[0].GetProperty("message").GetString()}");
        }

        return body.GetProperty("data");
    }

    private async Task<string> GetTokenAsync(CancellationToken cancellationToken)
    {
        await _tokenLock.WaitAsync(cancellationToken);
        try
        {
            if (_token is not null && _timeProvider.GetUtcNow() < _tokenExpires)
            {
                return _token;
            }

            using var response = await _http.PostAsync(
                _options.TokenUrl,
                new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["grant_type"] = "client_credentials",
                    ["client_id"] = _options.ClientId,
                    ["client_secret"] = _options.ClientSecret,
                    ["scope"] = Scope,
                    ["audience"] = _options.TokenUrl,
                }),
                cancellationToken);
            response.EnsureSuccessStatusCode();

            var token = await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken);
            _token = token.GetProperty("access_token").GetString() ?? throw new InvalidOperationException("Stitch returned no access token.");
            var lifetime = token.TryGetProperty("expires_in", out var expires) ? expires.GetInt32() : 300;
            _tokenExpires = _timeProvider.GetUtcNow().AddSeconds(Math.Max(lifetime - 60, 0));
            return _token;
        }
        finally
        {
            _tokenLock.Release();
        }
    }
}
