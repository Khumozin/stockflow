using Amazon.DynamoDBv2;
using Amazon.DynamoDBv2.Model;
using Inventory.Tests.Support;
using StockFlow.Inventory.Domain.Entities;
using StockFlow.Inventory.Infrastructure.Persistence;
using StockFlow.Inventory.Infrastructure.Repositories;

namespace Inventory.Tests.Persistence;

public class SupplierRepositoryTests : IAsyncLifetime
{
    private readonly IAmazonDynamoDB _client = DynamoDbLocal.CreateClient();
    private SupplierRepository _repository = null!;

    public async Task InitializeAsync()
    {
        if (DynamoDbLocal.IsAvailable)
        {
            await DynamoDbLocal.EnsureTableAsync(_client, new CreateTableRequest
            {
                TableName = TableNames.Suppliers,
                BillingMode = BillingMode.PAY_PER_REQUEST,
                AttributeDefinitions = [new AttributeDefinition("Id", ScalarAttributeType.S)],
                KeySchema = [new KeySchemaElement("Id", KeyType.HASH)],
            });
        }

        _repository = new SupplierRepository(_client);
    }

    public Task DisposeAsync()
    {
        _client.Dispose();
        return Task.CompletedTask;
    }

    private static Supplier NewSupplier() => new()
    {
        Id = Guid.NewGuid(),
        Name = "Acme",
        ContactName = "Jane",
        Email = "jane@acme.co.za",
        Phone = "123",
        Address = "1 Main Rd",
        CreatedAt = new DateTime(2026, 12, 1, 8, 30, 0, DateTimeKind.Utc),
        UpdatedAt = new DateTime(2026, 12, 2, 9, 45, 0, DateTimeKind.Utc),
    };

    [DynamoDbFact]
    public async Task AddAsync_ThenGetById_ReturnsTheSameSupplier()
    {
        var supplier = NewSupplier();

        await _repository.AddAsync(supplier, default);
        var loaded = await _repository.GetByIdAsync(supplier.Id, default);

        Assert.NotNull(loaded);
        Assert.Equal(supplier.Name, loaded.Name);
        Assert.Equal(supplier.Email, loaded.Email);
        Assert.Equal(supplier.CreatedAt, loaded.CreatedAt);
        Assert.Equal(supplier.UpdatedAt, loaded.UpdatedAt);
    }

    [DynamoDbFact]
    public async Task GetByIdAsync_UnknownId_ReturnsNull()
    {
        Assert.Null(await _repository.GetByIdAsync(Guid.NewGuid(), default));
    }

    [DynamoDbFact]
    public async Task UpdateAsync_ExistingSupplier_PersistsChanges()
    {
        var supplier = NewSupplier();
        await _repository.AddAsync(supplier, default);
        supplier.Name = "Renamed";

        var updated = await _repository.UpdateAsync(supplier, default);

        Assert.True(updated);
        Assert.Equal("Renamed", (await _repository.GetByIdAsync(supplier.Id, default))!.Name);
    }

    [DynamoDbFact]
    public async Task UpdateAsync_MissingSupplier_ReturnsFalseAndDoesNotCreateIt()
    {
        var supplier = NewSupplier();

        var updated = await _repository.UpdateAsync(supplier, default);

        Assert.False(updated);
        Assert.Null(await _repository.GetByIdAsync(supplier.Id, default));
    }

    [DynamoDbFact]
    public async Task DeleteAsync_ExistingThenMissing_ReturnsTrueThenFalse()
    {
        var supplier = NewSupplier();
        await _repository.AddAsync(supplier, default);

        Assert.True(await _repository.DeleteAsync(supplier.Id, default));
        Assert.False(await _repository.DeleteAsync(supplier.Id, default));
    }

    [DynamoDbFact]
    public async Task GetAllAsync_AfterAdding_IncludesTheSupplier()
    {
        var supplier = NewSupplier();
        await _repository.AddAsync(supplier, default);

        var all = await _repository.GetAllAsync(default);

        Assert.Contains(all, s => s.Id == supplier.Id);
    }
}
