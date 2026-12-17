using Amazon.DynamoDBv2;
using Amazon.DynamoDBv2.Model;
using StockFlow.Inventory.Application.Contracts.Infrastructure;
using StockFlow.Inventory.Domain.Entities;
using StockFlow.Inventory.Infrastructure.Persistence;
using static StockFlow.Inventory.Infrastructure.Persistence.AttributeValues;

namespace StockFlow.Inventory.Infrastructure.Repositories;

/// <summary>
/// Movements are read by product (table key, newest first) or across all products via the
/// <c>AllMovements</c> index. Its single constant partition is fine at this project's volume.
/// </summary>
public class StockMovementRepository : IStockMovementRepository
{
    public const string AllMovementsIndex = "AllMovements";

    private readonly IAmazonDynamoDB _dynamoDb;

    public StockMovementRepository(IAmazonDynamoDB dynamoDb)
    {
        _dynamoDb = dynamoDb;
    }

    public async Task<IReadOnlyList<StockMovement>> GetForProductAsync(Guid productId, int limit, CancellationToken cancellationToken)
    {
        var response = await _dynamoDb.QueryAsync(
            new QueryRequest
            {
                TableName = TableNames.StockMovements,
                KeyConditionExpression = "ProductId = :product",
                ExpressionAttributeValues = new Dictionary<string, AttributeValue> { [":product"] = S(productId) },
                ScanIndexForward = false,
                Limit = limit,
            },
            cancellationToken);

        return response.Items.Select(StockMovementItems.FromItem).ToList();
    }

    public async Task<IReadOnlyList<StockMovement>> GetRecentAsync(int limit, CancellationToken cancellationToken)
    {
        var response = await _dynamoDb.QueryAsync(
            new QueryRequest
            {
                TableName = TableNames.StockMovements,
                IndexName = AllMovementsIndex,
                KeyConditionExpression = "#partition = :all",
                ExpressionAttributeNames = new Dictionary<string, string> { ["#partition"] = "Partition" },
                ExpressionAttributeValues = new Dictionary<string, AttributeValue> { [":all"] = S(StockMovementItems.AllPartition) },
                ScanIndexForward = false,
                Limit = limit,
            },
            cancellationToken);

        return response.Items.Select(StockMovementItems.FromItem).ToList();
    }
}
