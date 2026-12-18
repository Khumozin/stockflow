using System.ComponentModel.DataAnnotations;

namespace StockFlow.Bff.Models;

/// <summary>What the browser sends. The supplier's name is looked up by the BFF, not trusted from the browser.</summary>
public class InitiatePaymentRequest
{
    [Required(ErrorMessage = "Supplier is required.")]
    public Guid? SupplierId { get; set; }

    [Required(ErrorMessage = "Invoice reference is required.")]
    [StringLength(20, ErrorMessage = "Invoice reference must not exceed 20 characters.")]
    [RegularExpression("^[A-Za-z0-9._/-]*$", ErrorMessage = "Invoice reference may only contain letters, numbers, dots, dashes, slashes and underscores.")]
    public string InvoiceReference { get; set; } = string.Empty;

    [Range(0.01, 10_000_000, ErrorMessage = "Amount must be between 0.01 and 10000000.")]
    public decimal Amount { get; set; }
}

/// <summary>What the BFF sends to the Payment service.</summary>
public class InitiatePaymentBody
{
    public Guid SupplierId { get; set; }
    public string SupplierName { get; set; } = string.Empty;
    public string InvoiceReference { get; set; } = string.Empty;
    public decimal Amount { get; set; }
}

public class PaymentResponse
{
    public Guid Id { get; set; }
    public Guid SupplierId { get; set; }
    public string SupplierName { get; set; } = string.Empty;
    public string InvoiceReference { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string Status { get; set; } = string.Empty;
    public string Provider { get; set; } = string.Empty;
    public string? RedirectUrl { get; set; }
    public string? FailureReason { get; set; }
    public string CreatedByName { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
}
