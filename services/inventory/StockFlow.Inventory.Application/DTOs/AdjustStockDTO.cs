namespace StockFlow.Inventory.Application.DTOs;

public class AdjustStockDTO
{
    public Guid ProductId { get; set; }

    /// <summary>"Increase" or "Decrease".</summary>
    public string Type { get; set; } = string.Empty;

    public int Quantity { get; set; }
    public string Reason { get; set; } = string.Empty;
}
