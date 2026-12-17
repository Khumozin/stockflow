using Amazon.DynamoDBv2;
using Amazon.DynamoDBv2.Model;
using Inventory.Tests.Support;
using StockFlow.Inventory.Application.Exceptions;
using StockFlow.Inventory.Domain.Entities;
using StockFlow.Inventory.Infrastructure.Persistence;
using StockFlow.Inventory.Infrastructure.Repositories;

namespace Inventory.Tests.Persistence;

public class ProductRepositoryTests : IAsyncLifetime
{
    private readonly IAmazonDynamoDB _client = DynamoDbLocal.CreateClient();
    private ProductRepository _repository = null!;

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

        _repository = new ProductRepository(_client);
    }

    public Task DisposeAsync()
    {
        _client.Dispose();
        return Task.CompletedTask;
    }

    private static Product NewProduct(string? sku = null, int quantity = 5) => new()
    {
        Id = Guid.NewGuid(),
        Name = "Widget",
        Sku = sku ?? $"T-{Guid.NewGuid():N}",
        Description = "desc",
        UnitPrice = 19.99m,
        Quantity = quantity,
        ReorderLevel = 2,
        SupplierId = Guid.NewGuid(),
        CreatedAt = new DateTime(2026, 12, 1, 8, 0, 0, DateTimeKind.Utc),
        UpdatedAt = new DateTime(2026, 12, 1, 8, 0, 0, DateTimeKind.Utc),
    };

    private static StockMovement MovementFor(Product product) => new()
    {
        Id = Guid.NewGuid(),
        ProductId = product.Id,
        Type = StockMovementType.Increase,
        Quantity = product.Quantity,
        QuantityAfter = product.Quantity,
        Reason = "Initial stock",
        CreatedBy = "user-1",
        CreatedAt = product.CreatedAt,
        UpdatedAt = product.CreatedAt,
    };

    private async Task<int> MovementCountAsync(Guid productId)
    {
        var response = await _client.QueryAsync(new QueryRequest
        {
            TableName = TableNames.StockMovements,
            KeyConditionExpression = "ProductId = :p",
            ExpressionAttributeValues = new() { [":p"] = new AttributeValue { S = productId.ToString() } },
        });
        return response.Count ?? 0;
    }

    [DynamoDbFact]
    public async Task AddAsync_WithInitialMovement_PersistsProductAndMovementTogether()
    {
        var product = NewProduct();

        await _repository.AddAsync(product, MovementFor(product), default);

        var loaded = await _repository.GetByIdAsync(product.Id, default);
        Assert.NotNull(loaded);
        Assert.Equal(19.99m, loaded.UnitPrice);
        Assert.Equal(5, loaded.Quantity);
        Assert.Equal(1, await MovementCountAsync(product.Id));
    }

    [DynamoDbFact]
    public async Task AddAsync_DuplicateSku_ThrowsConflictAndWritesNothing()
    {
        var first = NewProduct();
        await _repository.AddAsync(first, null, default);
        var duplicate = NewProduct(first.Sku);

        await Assert.ThrowsAsync<ConflictException>(() => _repository.AddAsync(duplicate, MovementFor(duplicate), default));

        Assert.Null(await _repository.GetByIdAsync(duplicate.Id, default));
        Assert.Equal(0, await MovementCountAsync(duplicate.Id));
    }

    [DynamoDbFact]
    public async Task UpdateAsync_ExistingProduct_ChangesEditableFieldsAndKeepsQuantity()
    {
        var product = NewProduct(quantity: 9);
        await _repository.AddAsync(product, null, default);
        var edited = NewProduct();
        edited.Id = product.Id;
        edited.Sku = product.Sku;
        edited.Name = "Renamed";
        edited.Quantity = 999; // must be ignored
        edited.UpdatedAt = product.UpdatedAt.AddHours(1);

        Assert.True(await _repository.UpdateAsync(edited, default));

        var loaded = (await _repository.GetByIdAsync(product.Id, default))!;
        Assert.Equal("Renamed", loaded.Name);
        Assert.Equal(9, loaded.Quantity);
        Assert.Equal(product.Sku, loaded.Sku);
    }

    [DynamoDbFact]
    public async Task UpdateAsync_MissingProduct_ReturnsFalseAndDoesNotCreateIt()
    {
        var product = NewProduct();

        Assert.False(await _repository.UpdateAsync(product, default));
        Assert.Null(await _repository.GetByIdAsync(product.Id, default));
    }

    [DynamoDbFact]
    public async Task DeleteAsync_ExistingProduct_ReleasesItsSku()
    {
        var product = NewProduct();
        await _repository.AddAsync(product, null, default);

        Assert.True(await _repository.DeleteAsync(product, default));

        var reused = NewProduct(product.Sku);
        await _repository.AddAsync(reused, null, default);
        Assert.NotNull(await _repository.GetByIdAsync(reused.Id, default));
    }

    [DynamoDbFact]
    public async Task DeleteAsync_MissingProduct_ReturnsFalse()
    {
        Assert.False(await _repository.DeleteAsync(NewProduct(), default));
    }

    [DynamoDbFact]
    public async Task GetAllAsync_ExcludesSkuLockItems()
    {
        var product = NewProduct();
        await _repository.AddAsync(product, null, default);

        var all = await _repository.GetAllAsync(default);

        Assert.Contains(all, p => p.Id == product.Id);
        Assert.DoesNotContain(all, p => p.Sku.StartsWith("SKU#"));
    }

    [DynamoDbFact]
    public async Task AnyForSupplierAsync_ReflectsProductsOfThatSupplier()
    {
        var product = NewProduct();
        await _repository.AddAsync(product, null, default);

        Assert.True(await _repository.AnyForSupplierAsync(product.SupplierId, default));
        Assert.False(await _repository.AnyForSupplierAsync(Guid.NewGuid(), default));
    }

    [DynamoDbFact]
    public async Task SetImageKeyAsync_FirstThenSecond_ReturnsPreviousKeyAndKeepsOtherFields()
    {
        var product = NewProduct(quantity: 4);
        await _repository.AddAsync(product, null, default);
        var updatedAt = product.UpdatedAt.AddMinutes(10);

        var first = await _repository.SetImageKeyAsync(product.Id, "products/a/1.png", updatedAt, default);
        var second = await _repository.SetImageKeyAsync(product.Id, "products/a/2.png", updatedAt, default);

        Assert.NotNull(first);
        Assert.Null(first.PreviousKey);
        Assert.Equal("products/a/1.png", second!.PreviousKey);
        var loaded = (await _repository.GetByIdAsync(product.Id, default))!;
        Assert.Equal("products/a/2.png", loaded.ImageKey);
        Assert.Equal(4, loaded.Quantity);
        Assert.Equal(product.Name, loaded.Name);
    }

    [DynamoDbFact]
    public async Task SetImageKeyAsync_MissingProduct_ReturnsNullAndDoesNotCreateIt()
    {
        var id = Guid.NewGuid();

        Assert.Null(await _repository.SetImageKeyAsync(id, "products/x/1.png", DateTime.UtcNow, default));
        Assert.Null(await _repository.GetByIdAsync(id, default));
    }
}
