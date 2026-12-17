using StockFlow.Inventory.Application.DTOs;
using StockFlow.Inventory.Domain.Entities;

namespace StockFlow.Inventory.Application.Mappings;

public static class StockMovementMappings
{
    public static StockMovementDTO ToDTO(this StockMovement movement) => new()
    {
        Id = movement.Id,
        ProductId = movement.ProductId,
        Type = movement.Type.ToString(),
        Quantity = movement.Quantity,
        QuantityAfter = movement.QuantityAfter,
        Reason = movement.Reason,
        CreatedByName = movement.CreatedByName,
        CreatedAt = movement.CreatedAt,
    };
}
