namespace StockFlow.Bff.Models;

public class LowStockProduct
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Sku { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public int ReorderLevel { get; set; }
    public string SupplierName { get; set; } = string.Empty;
}

public class DashboardResponse
{
    public int TotalProducts { get; set; }
    public int TotalSuppliers { get; set; }

    /// <summary>Sum of unit price times quantity over all products, in rand.</summary>
    public decimal TotalStockValue { get; set; }

    /// <summary>How many products are at or below their reorder level (the list below is capped).</summary>
    public int LowStockCount { get; set; }

    public List<LowStockProduct> LowStockProducts { get; set; } = [];
    public List<StockMovementResponse> RecentMovements { get; set; } = [];

    /// <summary>Null for Staff, who may not see payments.</summary>
    public List<PaymentResponse>? RecentPayments { get; set; }
}
