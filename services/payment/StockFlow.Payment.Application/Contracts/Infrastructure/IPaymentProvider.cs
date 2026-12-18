using StockFlow.Payment.Domain.Entities;

namespace StockFlow.Payment.Application.Contracts.Infrastructure;

/// <summary>What the provider needs to start a payment.</summary>
public record PaymentInitiation(Guid PaymentId, decimal Amount, string InvoiceReference, string SupplierName);

/// <summary>The provider accepted the request. <see cref="RedirectUrl"/> is where the payer approves it, if the provider needs that.</summary>
public record InitiatedPayment(string Reference, string? RedirectUrl);

/// <summary>The provider's own view of a payment, fetched from the provider itself and never from a browser or a webhook body.</summary>
public record ProviderPaymentState(PaymentStatus Status, string? FailureReason);

/// <summary>A webhook delivery that passed signature verification. Only identifies the payment; its status is re-fetched.</summary>
public record VerifiedWebhook(string EventId, string Reference);

public interface IPaymentProvider
{
    string Name { get; }

    Task<InitiatedPayment> InitiateAsync(PaymentInitiation initiation, CancellationToken cancellationToken);

    /// <summary>Asks the provider for the current state of a payment.</summary>
    Task<ProviderPaymentState> GetStateAsync(string reference, CancellationToken cancellationToken);

    /// <summary>
    /// Checks a webhook's signature against the raw body and returns which payment it is about,
    /// or null when the signature is missing, wrong or too old, or the provider sends no webhooks.
    /// </summary>
    VerifiedWebhook? VerifyWebhook(string rawBody, IReadOnlyDictionary<string, string> headers);
}
