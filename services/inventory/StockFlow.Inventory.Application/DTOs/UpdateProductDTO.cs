namespace StockFlow.Inventory.Application.DTOs;

/// <summary>Editable product fields. SKU and quantity are deliberately absent: see the product design notes.</summary>
public class UpdateProductDTO : IProductDTO
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal UnitPrice { get; set; }
    public int ReorderLevel { get; set; }
    public Guid SupplierId { get; set; }
}
