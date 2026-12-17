using Amazon.DynamoDBv2;
using Amazon.DynamoDBv2.Model;
using StockFlow.Inventory.Application.Contracts.Infrastructure;
using StockFlow.Inventory.Domain.Entities;
using StockFlow.Inventory.Infrastructure.Persistence;
using static StockFlow.Inventory.Infrastructure.Persistence.AttributeValues;

namespace StockFlow.Inventory.Infrastructure.Repositories;

/// <summary>
/// Suppliers table: partition key <c>Id</c>. The set is small and always listed in full, so a scan is fine here.
/// </summary>
public class SupplierRepository : ISupplierRepository
{
    private readonly IAmazonDynamoDB _dynamoDb;

    public SupplierRepository(IAmazonDynamoDB dynamoDb)
    {
        _dynamoDb = dynamoDb;
    }

    public async Task<IReadOnlyList<Supplier>> GetAllAsync(CancellationToken cancellationToken)
    {
        var suppliers = new List<Supplier>();
        Dictionary<string, AttributeValue>? startKey = null;

        do
        {
            var response = await _dynamoDb.ScanAsync(
                new ScanRequest { TableName = TableNames.Suppliers, ExclusiveStartKey = startKey },
                cancellationToken);
            suppliers.AddRange(response.Items.Select(FromItem));
            startKey = response.LastEvaluatedKey is { Count: > 0 } ? response.LastEvaluatedKey : null;
        }
        while (startKey is not null);

        return suppliers;
    }

    public async Task<Supplier?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var response = await _dynamoDb.GetItemAsync(
            new GetItemRequest
            {
                TableName = TableNames.Suppliers,
                Key = new Dictionary<string, AttributeValue> { ["Id"] = S(id) },
                ConsistentRead = true,
            },
            cancellationToken);

        return response.IsItemSet ? FromItem(response.Item) : null;
    }

    public async Task AddAsync(Supplier supplier, CancellationToken cancellationToken)
    {
        await _dynamoDb.PutItemAsync(
            new PutItemRequest
            {
                TableName = TableNames.Suppliers,
                Item = ToItem(supplier),
                ConditionExpression = "attribute_not_exists(Id)",
            },
            cancellationToken);
    }

    public async Task<bool> UpdateAsync(Supplier supplier, CancellationToken cancellationToken)
    {
        try
        {
            await _dynamoDb.PutItemAsync(
                new PutItemRequest
                {
                    TableName = TableNames.Suppliers,
                    Item = ToItem(supplier),
                    ConditionExpression = "attribute_exists(Id)",
                },
                cancellationToken);
            return true;
        }
        catch (ConditionalCheckFailedException)
        {
            return false;
        }
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            await _dynamoDb.DeleteItemAsync(
                new DeleteItemRequest
                {
                    TableName = TableNames.Suppliers,
                    Key = new Dictionary<string, AttributeValue> { ["Id"] = S(id) },
                    ConditionExpression = "attribute_exists(Id)",
                },
                cancellationToken);
            return true;
        }
        catch (ConditionalCheckFailedException)
        {
            return false;
        }
    }

    private static Dictionary<string, AttributeValue> ToItem(Supplier supplier) => new()
    {
        ["Id"] = S(supplier.Id),
        ["Name"] = S(supplier.Name),
        ["ContactName"] = S(supplier.ContactName),
        ["Email"] = S(supplier.Email),
        ["Phone"] = S(supplier.Phone),
        ["Address"] = S(supplier.Address),
        ["CreatedAt"] = Date(supplier.CreatedAt),
        ["UpdatedAt"] = Date(supplier.UpdatedAt),
    };

    private static Supplier FromItem(Dictionary<string, AttributeValue> item) => new()
    {
        Id = item.GetGuid("Id"),
        Name = item.GetString("Name"),
        ContactName = item.GetString("ContactName"),
        Email = item.GetString("Email"),
        Phone = item.GetString("Phone"),
        Address = item.GetString("Address"),
        CreatedAt = item.GetDate("CreatedAt"),
        UpdatedAt = item.GetDate("UpdatedAt"),
    };
}
