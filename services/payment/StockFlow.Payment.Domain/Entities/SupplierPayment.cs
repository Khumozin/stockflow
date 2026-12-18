using StockFlow.Payment.Domain.Common;

namespace StockFlow.Payment.Domain.Entities;

public enum PaymentStatus
{
    Pending,
    Succeeded,
    Failed,
    Cancelled,
}

/// <summary>A payment from the business to a supplier for one invoice, in South African rand.</summary>
public class SupplierPayment : BaseDomainEntity
{
    public Guid SupplierId { get; set; }

    /// <summary>Supplier name at the time of payment, so history stays readable if the supplier is renamed or deleted.</summary>
    public string SupplierName { get; set; } = string.Empty;

    public string InvoiceReference { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public PaymentStatus Status { get; set; } = PaymentStatus.Pending;

    /// <summary>Which provider handled it: "Mock" or "Stitch".</summary>
    public string Provider { get; set; } = string.Empty;

    /// <summary>The provider's own id for this payment. Null until the provider accepted the request.</summary>
    public string? ProviderReference { get; set; }

    /// <summary>Where the payer completes the payment (their bank's approval page). Null for the mock provider.</summary>
    public string? RedirectUrl { get; set; }

    public string? FailureReason { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public string CreatedByName { get; set; } = string.Empty;
    public DateTime? CompletedAt { get; set; }
}
