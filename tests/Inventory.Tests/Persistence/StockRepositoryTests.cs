using Amazon.DynamoDBv2;
using Amazon.DynamoDBv2.Model;
using Inventory.Tests.Support;
using StockFlow.Inventory.Application.Exceptions;
using StockFlow.Inventory.Domain.Entities;
using StockFlow.Inventory.Infrastructure.Persistence;
using StockFlow.Inventory.Infrastructure.Repositories;

namespace Inventory.Tests.Persistence;

public class StockRepositoryTests : IAsyncLifetime
{
    private readonly IAmazonDynamoDB _client = DynamoDbLocal.CreateClient();
    private ProductRepository _products = null!;
    private StockMovementRepository _movements = null!;

    public async Task InitializeAsync()
    {
        if (DynamoDbLocal.IsAvailable)
        {
            await DynamoDbLocal.EnsureTableAsync(_client, new CreateTableRequest
            {
                TableName = TableNames.Products,
                BillingMode = BillingMode.PAY_PER_REQUEST,
                AttributeDefinitions = [new AttributeDefinition("Id", ScalarAttributeType.S)],
                KeySchema = [new KeySchemaElement("Id", KeyType.HASH)],
            });
            await DynamoDbLocal.EnsureTableAsync(_client, StockMovementTable.Request());
        }

        _products = new ProductRepository(_client);
        _movements = new StockMovementRepository(_client);
    }

    public Task DisposeAsync()
    {
        _client.Dispose();
        return Task.CompletedTask;
    }

    private async Task<Product> SeedProductAsync(int quantity)
    {
        var created = new DateTime(2026, 12, 1, 8, 0, 0, DateTimeKind.Utc);
        var product = new Product
        {
            Id = Guid.NewGuid(),
            Name = "Widget",
            Sku = $"S-{Guid.NewGuid():N}",
            UnitPrice = 5,
            Quantity = quantity,
            SupplierId = Guid.NewGuid(),
            CreatedAt = created,
            UpdatedAt = created,
        };
        await _products.AddAsync(product, null, default);
        return product;
    }

    private static StockMovement Movement(Guid productId, StockMovementType type, int quantity, int after, DateTime at) => new()
    {
        Id = Guid.NewGuid(),
        ProductId = productId,
        Type = type,
        Quantity = quantity,
        QuantityAfter = after,
        Reason = "Test",
        CreatedBy = "user-1",
        CreatedByName = "Thandi",
        CreatedAt = at,
        UpdatedAt = at,
    };

    [DynamoDbFact]
    public async Task AdjustStockAsync_MatchingQuantity_UpdatesQuantityAndStoresMovement()
    {
        var product = await SeedProductAsync(10);
        var at = new DateTime(2026, 12, 2, 9, 0, 0, DateTimeKind.Utc);

        await _products.AdjustStockAsync(product.Id, 10, 7, at, Movement(product.Id, StockMovementType.Decrease, 3, 7, at), default);

        var loaded = await _products.GetByIdAsync(product.Id, default);
        Assert.Equal(7, loaded!.Quantity);
        Assert.Equal(at, loaded.UpdatedAt);
        var movement = Assert.Single(await _movements.GetForProductAsync(product.Id, 10, default));
        Assert.Equal(7, movement.QuantityAfter);
        Assert.Equal("Thandi", movement.CreatedByName);
    }

    [DynamoDbFact]
    public async Task AdjustStockAsync_StaleExpectedQuantity_ThrowsConflictAndWritesNothing()
    {
        var product = await SeedProductAsync(10);
        var at = DateTime.UtcNow;

        await Assert.ThrowsAsync<ConflictException>(() =>
            _products.AdjustStockAsync(product.Id, 9, 4, at, Movement(product.Id, StockMovementType.Decrease, 5, 4, at), default));

        Assert.Equal(10, (await _products.GetByIdAsync(product.Id, default))!.Quantity);
        Assert.Empty(await _movements.GetForProductAsync(product.Id, 10, default));
    }

    [DynamoDbFact]
    public async Task AdjustStockAsync_MissingProduct_ThrowsConflictAndCreatesNothing()
    {
        var id = Guid.NewGuid();
        var at = DateTime.UtcNow;

        await Assert.ThrowsAsync<ConflictException>(() =>
            _products.AdjustStockAsync(id, 0, 1, at, Movement(id, StockMovementType.Increase, 1, 1, at), default));

        Assert.Null(await _products.GetByIdAsync(id, default));
        Assert.Empty(await _movements.GetForProductAsync(id, 10, default));
    }

    [DynamoDbFact]
    public async Task GetForProductAsync_SeveralMovements_ReturnsNewestFirstAndHonoursLimit()
    {
        var product = await SeedProductAsync(0);
        var start = new DateTime(2026, 12, 3, 9, 0, 0, DateTimeKind.Utc);
        for (var i = 0; i < 3; i++)
        {
            var at = start.AddMinutes(i);
            await _products.AdjustStockAsync(product.Id, i, i + 1, at, Movement(product.Id, StockMovementType.Increase, 1, i + 1, at), default);
        }

        var all = await _movements.GetForProductAsync(product.Id, 10, default);
        var limited = await _movements.GetForProductAsync(product.Id, 2, default);

        Assert.Equal([3, 2, 1], all.Select(m => m.QuantityAfter));
        Assert.Equal([3, 2], limited.Select(m => m.QuantityAfter));
    }

    [DynamoDbFact]
    public async Task GetRecentAsync_MovementsAcrossProducts_ReturnsNewestFirst()
    {
        var first = await SeedProductAsync(0);
        var second = await SeedProductAsync(0);
        var future = DateTime.UtcNow.AddYears(5);
        await _products.AdjustStockAsync(first.Id, 0, 1, future, Movement(first.Id, StockMovementType.Increase, 1, 1, future), default);
        var later = future.AddMinutes(1);
        await _products.AdjustStockAsync(second.Id, 0, 1, later, Movement(second.Id, StockMovementType.Increase, 1, 1, later), default);

        // Earlier runs leave future-dated rows behind, so compare positions instead of expecting exactly these two.
        var ids = (await _movements.GetRecentAsync(500, default)).Select(m => m.ProductId).ToList();

        Assert.True(ids.IndexOf(second.Id) >= 0 && ids.IndexOf(second.Id) < ids.IndexOf(first.Id));
    }
}
