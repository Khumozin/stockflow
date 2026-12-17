using Amazon.DynamoDBv2;
using Amazon.DynamoDBv2.Model;
using StockFlow.Inventory.Application.Contracts.Infrastructure;
using StockFlow.Inventory.Application.Exceptions;
using StockFlow.Inventory.Domain.Entities;
using StockFlow.Inventory.Infrastructure.Persistence;
using static StockFlow.Inventory.Infrastructure.Persistence.AttributeValues;

namespace StockFlow.Inventory.Infrastructure.Repositories;

/// <summary>
/// Products table: partition key <c>Id</c>. Each product has a companion lock item with
/// <c>Id = "SKU#{sku}"</c>; writing both in one transaction makes SKUs unique without a read-then-write race.
/// </summary>
public class ProductRepository : IProductRepository
{
    private const string SkuLockPrefix = "SKU#";

    private readonly IAmazonDynamoDB _dynamoDb;

    public ProductRepository(IAmazonDynamoDB dynamoDb)
    {
        _dynamoDb = dynamoDb;
    }

    public async Task<IReadOnlyList<Product>> GetAllAsync(CancellationToken cancellationToken)
    {
        var products = new List<Product>();
        await foreach (var item in ScanAsync(null, null, null, cancellationToken))
        {
            products.Add(FromItem(item));
        }

        return products;
    }

    public async Task<Product?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var response = await _dynamoDb.GetItemAsync(
            new GetItemRequest
            {
                TableName = TableNames.Products,
                Key = new Dictionary<string, AttributeValue> { ["Id"] = S(id) },
                ConsistentRead = true,
            },
            cancellationToken);

        return response.IsItemSet ? FromItem(response.Item) : null;
    }

    public async Task<bool> AnyForSupplierAsync(Guid supplierId, CancellationToken cancellationToken)
    {
        await foreach (var _ in ScanAsync(
                           "SupplierId = :supplier",
                           new Dictionary<string, AttributeValue> { [":supplier"] = S(supplierId) },
                           "Id",
                           cancellationToken))
        {
            return true;
        }

        return false;
    }

    public async Task AddAsync(Product product, StockMovement? initialMovement, CancellationToken cancellationToken)
    {
        var items = new List<TransactWriteItem>
        {
            new()
            {
                Put = new Put
                {
                    TableName = TableNames.Products,
                    Item = ToItem(product),
                    ConditionExpression = "attribute_not_exists(Id)",
                },
            },
            new()
            {
                Put = new Put
                {
                    TableName = TableNames.Products,
                    Item = new Dictionary<string, AttributeValue> { ["Id"] = S(SkuLockPrefix + product.Sku), ["ProductId"] = S(product.Id) },
                    ConditionExpression = "attribute_not_exists(Id)",
                },
            },
        };

        if (initialMovement is not null)
        {
            items.Add(new TransactWriteItem
            {
                Put = new Put { TableName = TableNames.StockMovements, Item = StockMovementItems.ToItem(initialMovement) },
            });
        }

        try
        {
            await _dynamoDb.TransactWriteItemsAsync(new TransactWriteItemsRequest { TransactItems = items }, cancellationToken);
        }
        catch (TransactionCanceledException ex) when (ex.CancellationReasons?.Count > 1 && ex.CancellationReasons[1].Code == "ConditionalCheckFailed")
        {
            throw new ConflictException($"A product with SKU '{product.Sku}' already exists.");
        }
    }

    public async Task<bool> UpdateAsync(Product product, CancellationToken cancellationToken)
    {
        try
        {
            await _dynamoDb.UpdateItemAsync(
                new UpdateItemRequest
                {
                    TableName = TableNames.Products,
                    Key = new Dictionary<string, AttributeValue> { ["Id"] = S(product.Id) },
                    UpdateExpression = "SET #name = :name, #description = :description, UnitPrice = :price, ReorderLevel = :reorder, SupplierId = :supplier, UpdatedAt = :updated",
                    ConditionExpression = "attribute_exists(Id)",
                    ExpressionAttributeNames = new Dictionary<string, string> { ["#name"] = "Name", ["#description"] = "Description" },
                    ExpressionAttributeValues = new Dictionary<string, AttributeValue>
                    {
                        [":name"] = S(product.Name),
                        [":description"] = S(product.Description),
                        [":price"] = Num(product.UnitPrice),
                        [":reorder"] = Num(product.ReorderLevel),
                        [":supplier"] = S(product.SupplierId),
                        [":updated"] = Date(product.UpdatedAt),
                    },
                },
                cancellationToken);
            return true;
        }
        catch (ConditionalCheckFailedException)
        {
            return false;
        }
    }

    public async Task AdjustStockAsync(
        Guid productId,
        int expectedQuantity,
        int newQuantity,
        DateTime updatedAt,
        StockMovement movement,
        CancellationToken cancellationToken)
    {
        try
        {
            await _dynamoDb.TransactWriteItemsAsync(
                new TransactWriteItemsRequest
                {
                    TransactItems =
                    [
                        new TransactWriteItem
                        {
                            Update = new Update
                            {
                                TableName = TableNames.Products,
                                Key = new Dictionary<string, AttributeValue> { ["Id"] = S(productId) },
                                UpdateExpression = "SET Quantity = :new, UpdatedAt = :updated",
                                // Fails if the product is gone or the quantity moved since it was read.
                                ConditionExpression = "attribute_exists(Id) AND Quantity = :expected",
                                ExpressionAttributeValues = new Dictionary<string, AttributeValue>
                                {
                                    [":new"] = Num(newQuantity),
                                    [":expected"] = Num(expectedQuantity),
                                    [":updated"] = Date(updatedAt),
                                },
                            },
                        },
                        new TransactWriteItem
                        {
                            Put = new Put { TableName = TableNames.StockMovements, Item = StockMovementItems.ToItem(movement) },
                        },
                    ],
                },
                cancellationToken);
        }
        catch (TransactionCanceledException ex) when (ex.CancellationReasons?.Count > 0 && ex.CancellationReasons[0].Code == "ConditionalCheckFailed")
        {
            throw new ConflictException("The stock level changed while you were adjusting it. Please refresh and try again.");
        }
    }

    public async Task<ImageKeyChange?> SetImageKeyAsync(Guid id, string imageKey, DateTime updatedAt, CancellationToken cancellationToken)
    {
        try
        {
            var response = await _dynamoDb.UpdateItemAsync(
                new UpdateItemRequest
                {
                    TableName = TableNames.Products,
                    Key = new Dictionary<string, AttributeValue> { ["Id"] = S(id) },
                    UpdateExpression = "SET ImageKey = :key, UpdatedAt = :updated",
                    ConditionExpression = "attribute_exists(Id)",
                    ExpressionAttributeValues = new Dictionary<string, AttributeValue>
                    {
                        [":key"] = S(imageKey),
                        [":updated"] = Date(updatedAt),
                    },
                    ReturnValues = ReturnValue.UPDATED_OLD,
                },
                cancellationToken);

            return new ImageKeyChange(response.Attributes.TryGetValue("ImageKey", out var previous) ? previous.S : null);
        }
        catch (ConditionalCheckFailedException)
        {
            return null;
        }
    }

    public async Task<bool> DeleteAsync(Product product, CancellationToken cancellationToken)
    {
        try
        {
            await _dynamoDb.TransactWriteItemsAsync(
                new TransactWriteItemsRequest
                {
                    TransactItems =
                    [
                        new TransactWriteItem
                        {
                            Delete = new Delete
                            {
                                TableName = TableNames.Products,
                                Key = new Dictionary<string, AttributeValue> { ["Id"] = S(product.Id) },
                                ConditionExpression = "attribute_exists(Id)",
                            },
                        },
                        new TransactWriteItem
                        {
                            Delete = new Delete
                            {
                                TableName = TableNames.Products,
                                Key = new Dictionary<string, AttributeValue> { ["Id"] = S(SkuLockPrefix + product.Sku) },
                            },
                        },
                    ],
                },
                cancellationToken);
            return true;
        }
        catch (TransactionCanceledException)
        {
            return false;
        }
    }

    /// <summary>Scans the table, skipping SKU lock items.</summary>
    private async IAsyncEnumerable<Dictionary<string, AttributeValue>> ScanAsync(
        string? filter,
        Dictionary<string, AttributeValue>? values,
        string? projection,
        [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var expressionValues = new Dictionary<string, AttributeValue>(values ?? []) { [":lock"] = S(SkuLockPrefix) };
        var filterExpression = "NOT begins_with(Id, :lock)" + (filter is null ? string.Empty : $" AND {filter}");
        Dictionary<string, AttributeValue>? startKey = null;

        do
        {
            var response = await _dynamoDb.ScanAsync(
                new ScanRequest
                {
                    TableName = TableNames.Products,
                    FilterExpression = filterExpression,
                    ExpressionAttributeValues = expressionValues,
                    ProjectionExpression = projection,
                    ExclusiveStartKey = startKey,
                },
                cancellationToken);

            foreach (var item in response.Items)
            {
                yield return item;
            }

            startKey = response.LastEvaluatedKey is { Count: > 0 } ? response.LastEvaluatedKey : null;
        }
        while (startKey is not null);
    }

    private static Dictionary<string, AttributeValue> ToItem(Product product)
    {
        var item = new Dictionary<string, AttributeValue>
        {
            ["Id"] = S(product.Id),
            ["Name"] = S(product.Name),
            ["Sku"] = S(product.Sku),
            ["Description"] = S(product.Description),
            ["UnitPrice"] = Num(product.UnitPrice),
            ["Quantity"] = Num(product.Quantity),
            ["ReorderLevel"] = Num(product.ReorderLevel),
            ["SupplierId"] = S(product.SupplierId),
            ["CreatedAt"] = Date(product.CreatedAt),
            ["UpdatedAt"] = Date(product.UpdatedAt),
        };

        if (!string.IsNullOrEmpty(product.ImageKey))
        {
            item["ImageKey"] = S(product.ImageKey);
        }

        return item;
    }

    private static Product FromItem(Dictionary<string, AttributeValue> item) => new()
    {
        Id = item.GetGuid("Id"),
        Name = item.GetString("Name"),
        Sku = item.GetString("Sku"),
        Description = item.GetString("Description"),
        UnitPrice = item.GetDecimal("UnitPrice"),
        Quantity = item.GetInt("Quantity"),
        ReorderLevel = item.GetInt("ReorderLevel"),
        SupplierId = item.GetGuid("SupplierId"),
        ImageKey = item.TryGetValue("ImageKey", out var key) ? key.S : null,
        CreatedAt = item.GetDate("CreatedAt"),
        UpdatedAt = item.GetDate("UpdatedAt"),
    };
}
