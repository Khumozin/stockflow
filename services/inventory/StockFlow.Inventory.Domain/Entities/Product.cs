using StockFlow.Inventory.Domain.Common;

namespace StockFlow.Inventory.Domain.Entities;

public class Product : BaseDomainEntity
{
    public string Name { get; set; } = string.Empty;
    public string Sku { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal UnitPrice { get; set; }
    public int Quantity { get; set; }
    public int ReorderLevel { get; set; }
    public Guid SupplierId { get; set; }

    /// <summary>S3 object key of the product image. Presigned URLs are generated on read, never stored.</summary>
    public string? ImageKey { get; set; }
}
