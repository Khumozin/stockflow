using Amazon.DynamoDBv2.Model;
using StockFlow.Payment.Domain.Entities;
using static StockFlow.Payment.Infrastructure.Persistence.AttributeValues;

namespace StockFlow.Payment.Infrastructure.Persistence;

/// <summary>Explicit mapping between <see cref="SupplierPayment"/> and its DynamoDB item.</summary>
internal static class PaymentItems
{
    /// <summary>Constant partition of the AllPayments index. One partition is fine at this project's volume.</summary>
    public const string AllPartition = "ALL";

    public static Dictionary<string, AttributeValue> ToItem(SupplierPayment payment)
    {
        var item = new Dictionary<string, AttributeValue>
        {
            ["Id"] = S(payment.Id),
            ["SupplierId"] = S(payment.SupplierId),
            ["SupplierName"] = S(payment.SupplierName),
            ["InvoiceReference"] = S(payment.InvoiceReference),
            ["Amount"] = Num(payment.Amount),
            ["Status"] = S(payment.Status.ToString()),
            ["Provider"] = S(payment.Provider),
            ["CreatedBy"] = S(payment.CreatedBy),
            ["CreatedByName"] = S(payment.CreatedByName),
            ["CreatedAt"] = Date(payment.CreatedAt),
            ["UpdatedAt"] = Date(payment.UpdatedAt),
            ["Partition"] = S(AllPartition),
            ["SortKey"] = S($"{payment.CreatedAt.ToUniversalTime():O}#{payment.Id}"),
        };

        // Index keys and empty strings are not allowed in DynamoDB, so optional values are simply left out.
        AddIfPresent(item, "ProviderReference", payment.ProviderReference);
        AddIfPresent(item, "RedirectUrl", payment.RedirectUrl);
        AddIfPresent(item, "FailureReason", payment.FailureReason);
        if (payment.CompletedAt is { } completedAt)
        {
            item["CompletedAt"] = Date(completedAt);
        }

        return item;
    }

    public static SupplierPayment FromItem(Dictionary<string, AttributeValue> item) => new()
    {
        Id = item.GetGuid("Id"),
        SupplierId = item.GetGuid("SupplierId"),
        SupplierName = item.GetString("SupplierName"),
        InvoiceReference = item.GetString("InvoiceReference"),
        Amount = item.GetDecimal("Amount"),
        Status = Enum.Parse<PaymentStatus>(item.GetString("Status")),
        Provider = item.GetString("Provider"),
        ProviderReference = item.TryGetValue("ProviderReference", out var reference) ? reference.S : null,
        RedirectUrl = item.TryGetValue("RedirectUrl", out var url) ? url.S : null,
        FailureReason = item.TryGetValue("FailureReason", out var failure) ? failure.S : null,
        CreatedBy = item.GetString("CreatedBy"),
        CreatedByName = item.GetString("CreatedByName"),
        CreatedAt = item.GetDate("CreatedAt"),
        UpdatedAt = item.GetDate("UpdatedAt"),
        CompletedAt = item.ContainsKey("CompletedAt") ? item.GetDate("CompletedAt") : null,
    };

    private static void AddIfPresent(Dictionary<string, AttributeValue> item, string name, string? value)
    {
        if (!string.IsNullOrEmpty(value))
        {
            item[name] = S(value);
        }
    }
}
