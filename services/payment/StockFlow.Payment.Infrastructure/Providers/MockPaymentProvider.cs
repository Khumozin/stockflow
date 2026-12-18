using System.Globalization;
using Microsoft.Extensions.Configuration;
using StockFlow.Payment.Application.Contracts.Infrastructure;
using StockFlow.Payment.Domain.Entities;

namespace StockFlow.Payment.Infrastructure.Providers;

/// <summary>
/// Stands in for a real provider when there are no credentials. No money moves and nothing talks to Stitch.
/// A payment stays Pending for <c>Payments:Mock:DelaySeconds</c> (default 5) and then succeeds, or fails if
/// the invoice reference contains "FAIL", so both outcomes can be shown. The outcome is encoded in the
/// reference, so it needs no stored state and survives restarts.
/// </summary>
public class MockPaymentProvider : IPaymentProvider
{
    private const string Prefix = "mock";

    private readonly TimeProvider _timeProvider;
    private readonly TimeSpan _delay;

    public MockPaymentProvider(IConfiguration configuration, TimeProvider timeProvider)
    {
        _timeProvider = timeProvider;
        _delay = TimeSpan.FromSeconds(configuration.GetValue("Payments:Mock:DelaySeconds", 5));
    }

    public string Name => "Mock";

    public Task<InitiatedPayment> InitiateAsync(PaymentInitiation initiation, CancellationToken cancellationToken)
    {
        var outcome = initiation.InvoiceReference.Contains("FAIL", StringComparison.OrdinalIgnoreCase) ? 'F' : 'S';
        var created = _timeProvider.GetUtcNow().ToUnixTimeSeconds();
        var reference = $"{Prefix}_{created}_{outcome}_{initiation.PaymentId:N}";
        return Task.FromResult(new InitiatedPayment(reference, null));
    }

    public Task<ProviderPaymentState> GetStateAsync(string reference, CancellationToken cancellationToken)
    {
        var parts = reference.Split('_');
        if (parts.Length < 4 || parts[0] != Prefix || !long.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out var created))
        {
            throw new InvalidOperationException($"'{reference}' is not a mock payment reference.");
        }

        var age = _timeProvider.GetUtcNow() - DateTimeOffset.FromUnixTimeSeconds(created);
        var state = age < _delay
            ? new ProviderPaymentState(PaymentStatus.Pending, null)
            : parts[2] == "F"
                ? new ProviderPaymentState(PaymentStatus.Failed, "Mock provider: simulated failure (invoice reference contains FAIL).")
                : new ProviderPaymentState(PaymentStatus.Succeeded, null);
        return Task.FromResult(state);
    }

    // The mock never calls back, so there is nothing to verify. Status is picked up by refreshing.
    public VerifiedWebhook? VerifyWebhook(string rawBody, IReadOnlyDictionary<string, string> headers) => null;
}
