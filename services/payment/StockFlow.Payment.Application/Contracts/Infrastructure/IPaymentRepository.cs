using StockFlow.Payment.Domain.Entities;

namespace StockFlow.Payment.Application.Contracts.Infrastructure;

public interface IPaymentRepository
{
    Task AddAsync(SupplierPayment payment, CancellationToken cancellationToken);

    Task<SupplierPayment?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    Task<SupplierPayment?> GetByProviderReferenceAsync(string reference, CancellationToken cancellationToken);

    /// <summary>Payments across all suppliers, newest first.</summary>
    Task<IReadOnlyList<SupplierPayment>> GetRecentAsync(int limit, CancellationToken cancellationToken);

    /// <summary>Stores the provider's reference and redirect URL once it accepted the request.</summary>
    Task SetProviderDetailsAsync(Guid id, string reference, string? redirectUrl, DateTime updatedAt, CancellationToken cancellationToken);

    /// <summary>
    /// Moves a payment out of Pending. Applies only while it is still Pending, so two deliveries of the same
    /// result (webhook plus poll, or a webhook retry) cannot both win.
    /// </summary>
    /// <returns>True if this call changed the payment; false if it was already settled.</returns>
    Task<bool> TryCompleteAsync(Guid id, PaymentStatus status, string? failureReason, DateTime completedAt, CancellationToken cancellationToken);
}
