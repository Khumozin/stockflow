using Microsoft.Extensions.Logging;
using StockFlow.Payment.Application.Contracts.Infrastructure;
using StockFlow.Payment.Domain.Entities;

namespace StockFlow.Payment.Application.Features;

/// <summary>
/// The one place a payment leaves Pending. Both the webhook and the status refresh come here, so they
/// follow the same rule: ask the provider, never believe the caller, and settle at most once.
/// </summary>
internal static class PaymentSettlement
{
    /// <summary>Fetches the provider's state for the payment and records it if it is final.</summary>
    /// <returns>The payment as stored after this call.</returns>
    public static async Task<SupplierPayment> SettleAsync(
        SupplierPayment payment,
        IPaymentProvider provider,
        IPaymentRepository repository,
        TimeProvider timeProvider,
        ILogger logger,
        CancellationToken cancellationToken)
    {
        if (payment.Status != PaymentStatus.Pending || payment.ProviderReference is null)
        {
            return payment;
        }

        ProviderPaymentState state;
        try
        {
            state = await provider.GetStateAsync(payment.ProviderReference, cancellationToken);
        }
        catch (HttpRequestException ex)
        {
            // Provider unreachable: the payment simply stays Pending and is checked again next time.
            logger.LogWarning(ex, "Could not reach {Provider} to check payment {PaymentId}", provider.Name, payment.Id);
            return payment;
        }

        if (state.Status == PaymentStatus.Pending)
        {
            return payment;
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;
        var applied = await repository.TryCompleteAsync(payment.Id, state.Status, state.FailureReason, now, cancellationToken);
        if (applied)
        {
            logger.LogInformation("Payment {PaymentId} settled as {Status}", payment.Id, state.Status);
        }

        // Re-read so a concurrent winner's result is what the caller sees.
        return await repository.GetByIdAsync(payment.Id, cancellationToken) ?? payment;
    }
}
