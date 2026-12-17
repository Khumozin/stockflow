namespace StockFlow.Inventory.Application.DTOs;

public interface ISupplierDTO
{
    string Name { get; set; }
    string ContactName { get; set; }
    string Email { get; set; }
    string Phone { get; set; }
    string Address { get; set; }
}
