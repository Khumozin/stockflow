namespace StockFlow.Inventory.Application.DTOs;

public interface IProductDTO
{
    string Name { get; set; }
    string Description { get; set; }
    decimal UnitPrice { get; set; }
    int ReorderLevel { get; set; }
    Guid SupplierId { get; set; }
}
