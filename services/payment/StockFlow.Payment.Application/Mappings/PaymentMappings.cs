using StockFlow.Payment.Application.DTOs;
using StockFlow.Payment.Domain.Entities;

namespace StockFlow.Payment.Application.Mappings;

public static class PaymentMappings
{
    public static PaymentDTO ToDTO(this SupplierPayment payment) => new()
    {
        Id = payment.Id,
        SupplierId = payment.SupplierId,
        SupplierName = payment.SupplierName,
        InvoiceReference = payment.InvoiceReference,
        Amount = payment.Amount,
        Status = payment.Status.ToString().ToUpperInvariant(),
        Provider = payment.Provider,
        // Once settled the approval link is useless, so it is not handed out any more.
        RedirectUrl = payment.Status == PaymentStatus.Pending ? payment.RedirectUrl : null,
        FailureReason = payment.FailureReason,
        CreatedByName = payment.CreatedByName,
        CreatedAt = payment.CreatedAt,
        CompletedAt = payment.CompletedAt,
    };
}
