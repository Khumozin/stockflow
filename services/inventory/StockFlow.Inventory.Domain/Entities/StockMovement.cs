using StockFlow.Inventory.Domain.Common;

namespace StockFlow.Inventory.Domain.Entities;

public enum StockMovementType
{
    Increase,
    Decrease,
}

public class StockMovement : BaseDomainEntity
{
    public Guid ProductId { get; set; }
    public StockMovementType Type { get; set; }

    /// <summary>Units moved. Always positive; <see cref="Type"/> gives the direction.</summary>
    public int Quantity { get; set; }

    public int QuantityAfter { get; set; }
    public string Reason { get; set; } = string.Empty;
    public string CreatedBy { get; set; } = string.Empty;

    /// <summary>Display name of the user at the time, so history stays readable without a user lookup.</summary>
    public string CreatedByName { get; set; } = string.Empty;
}
