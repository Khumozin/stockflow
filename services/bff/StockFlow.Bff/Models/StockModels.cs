using System.ComponentModel.DataAnnotations;

namespace StockFlow.Bff.Models;

public class StockAdjustmentRequest
{
    [Required(ErrorMessage = "Type is required.")]
    [RegularExpression("^(Increase|Decrease)$", ErrorMessage = "Type must be Increase or Decrease.")]
    public string Type { get; set; } = string.Empty;

    [Range(1, 1_000_000, ErrorMessage = "Quantity must be between 1 and 1000000.")]
    public int Quantity { get; set; }

    [Required(ErrorMessage = "Reason is required.")]
    [StringLength(200, ErrorMessage = "Reason must not exceed 200 characters.")]
    public string Reason { get; set; } = string.Empty;
}

public class InventoryStockMovement
{
    public Guid Id { get; set; }
    public Guid ProductId { get; set; }
    public string Type { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public int QuantityAfter { get; set; }
    public string Reason { get; set; } = string.Empty;
    public string CreatedByName { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

/// <summary>A movement plus the product's name and SKU, so the UI needs no second lookup.</summary>
public class StockMovementResponse : InventoryStockMovement
{
    public string ProductName { get; set; } = string.Empty;
    public string Sku { get; set; } = string.Empty;

    /// <summary>Adds the product's name and SKU to a movement. Movements for deleted products still show.</summary>
    public static StockMovementResponse From(InventoryStockMovement movement, IReadOnlyDictionary<Guid, InventoryProduct> products)
    {
        products.TryGetValue(movement.ProductId, out var product);
        return new StockMovementResponse
        {
            Id = movement.Id,
            ProductId = movement.ProductId,
            Type = movement.Type,
            Quantity = movement.Quantity,
            QuantityAfter = movement.QuantityAfter,
            Reason = movement.Reason,
            CreatedByName = movement.CreatedByName,
            CreatedAt = movement.CreatedAt,
            ProductName = product?.Name ?? "Deleted product",
            Sku = product?.Sku ?? string.Empty,
        };
    }
}
