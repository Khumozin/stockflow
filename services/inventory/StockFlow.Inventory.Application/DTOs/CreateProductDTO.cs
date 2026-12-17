namespace StockFlow.Inventory.Application.DTOs;

public class CreateProductDTO : IProductDTO
{
    public string Name { get; set; } = string.Empty;
    public string Sku { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal UnitPrice { get; set; }

    /// <summary>Opening stock. Recorded as an "Initial stock" movement.</summary>
    public int Quantity { get; set; }

    public int ReorderLevel { get; set; }
    public Guid SupplierId { get; set; }
}
