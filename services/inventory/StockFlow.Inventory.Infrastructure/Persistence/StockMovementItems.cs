using Amazon.DynamoDBv2.Model;
using StockFlow.Inventory.Domain.Entities;
using static StockFlow.Inventory.Infrastructure.Persistence.AttributeValues;

namespace StockFlow.Inventory.Infrastructure.Persistence;

/// <summary>
/// Stock movement table layout: partition key <c>ProductId</c>, sort key <c>SortKey</c> = "{CreatedAt:O}#{Id}".
/// The constant <c>Partition</c> attribute feeds the AllMovements index for "recent movements" queries.
/// </summary>
internal static class StockMovementItems
{
    public const string AllPartition = "ALL";

    public static Dictionary<string, AttributeValue> ToItem(StockMovement movement) => new()
    {
        ["ProductId"] = S(movement.ProductId),
        ["SortKey"] = S($"{movement.CreatedAt.ToUniversalTime():O}#{movement.Id}"),
        ["Partition"] = S(AllPartition),
        ["Id"] = S(movement.Id),
        ["Type"] = S(movement.Type.ToString()),
        ["Quantity"] = Num(movement.Quantity),
        ["QuantityAfter"] = Num(movement.QuantityAfter),
        ["Reason"] = S(movement.Reason),
        ["CreatedBy"] = S(movement.CreatedBy),
        ["CreatedByName"] = S(movement.CreatedByName),
        ["CreatedAt"] = Date(movement.CreatedAt),
        ["UpdatedAt"] = Date(movement.UpdatedAt),
    };

    public static StockMovement FromItem(Dictionary<string, AttributeValue> item) => new()
    {
        Id = item.GetGuid("Id"),
        ProductId = item.GetGuid("ProductId"),
        Type = Enum.Parse<StockMovementType>(item.GetString("Type")),
        Quantity = item.GetInt("Quantity"),
        QuantityAfter = item.GetInt("QuantityAfter"),
        Reason = item.GetString("Reason"),
        CreatedBy = item.GetString("CreatedBy"),
        CreatedByName = item.GetString("CreatedByName"),
        CreatedAt = item.GetDate("CreatedAt"),
        UpdatedAt = item.GetDate("UpdatedAt"),
    };
}
