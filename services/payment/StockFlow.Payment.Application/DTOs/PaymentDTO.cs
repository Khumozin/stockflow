namespace StockFlow.Payment.Application.DTOs;

public class PaymentDTO
{
    public Guid Id { get; set; }
    public Guid SupplierId { get; set; }
    public string SupplierName { get; set; } = string.Empty;
    public string InvoiceReference { get; set; } = string.Empty;
    public decimal Amount { get; set; }

    /// <summary>PENDING, SUCCEEDED, FAILED or CANCELLED.</summary>
    public string Status { get; set; } = string.Empty;

    public string Provider { get; set; } = string.Empty;
    public string? RedirectUrl { get; set; }
    public string? FailureReason { get; set; }
    public string CreatedByName { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
}
