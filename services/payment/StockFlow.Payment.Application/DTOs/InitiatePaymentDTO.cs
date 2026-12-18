namespace StockFlow.Payment.Application.DTOs;

public class InitiatePaymentDTO
{
    public Guid SupplierId { get; set; }
    public string SupplierName { get; set; } = string.Empty;
    public string InvoiceReference { get; set; } = string.Empty;
    public decimal Amount { get; set; }
}
