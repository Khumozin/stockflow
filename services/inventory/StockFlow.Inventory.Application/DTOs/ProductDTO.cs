namespace StockFlow.Inventory.Application.DTOs;

public class ProductDTO : IProductDTO
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Sku { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal UnitPrice { get; set; }
    public int Quantity { get; set; }
    public int ReorderLevel { get; set; }
    public Guid SupplierId { get; set; }

    /// <summary>Short-lived presigned URL, or null when the product has no image.</summary>
    public string? ImageUrl { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
