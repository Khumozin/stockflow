using Amazon.DynamoDBv2;
using Payment.Tests.Support;
using StockFlow.Payment.Domain.Entities;
using StockFlow.Payment.Infrastructure.Repositories;

namespace Payment.Tests.Persistence;

public class PaymentRepositoryTests : IAsyncLifetime
{
    private readonly IAmazonDynamoDB _client = DynamoDbLocal.CreateClient();
    private PaymentRepository _repository = null!;

    public async Task InitializeAsync()
    {
        if (DynamoDbLocal.IsAvailable)
        {
            await DynamoDbLocal.EnsureTableAsync(_client, PaymentTable.Request());
        }

        _repository = new PaymentRepository(_client);
    }

    public Task DisposeAsync()
    {
        _client.Dispose();
        return Task.CompletedTask;
    }

    private static SupplierPayment NewPayment(DateTime? createdAt = null)
    {
        var at = createdAt ?? new DateTime(2026, 12, 1, 8, 0, 0, DateTimeKind.Utc);
        return new SupplierPayment
        {
            Id = Guid.NewGuid(),
            SupplierId = Guid.NewGuid(),
            SupplierName = "Acme",
            InvoiceReference = "INV-1",
            Amount = 1250.5m,
            Status = PaymentStatus.Pending,
            Provider = "Mock",
            CreatedBy = "user-1",
            CreatedByName = "Thandi",
            CreatedAt = at,
            UpdatedAt = at,
        };
    }

    [DynamoDbFact]
    public async Task AddAsync_NewPayment_RoundTripsAllFieldsWithoutAProviderReferenceYet()
    {
        var payment = NewPayment();

        await _repository.AddAsync(payment, default);

        var loaded = await _repository.GetByIdAsync(payment.Id, default);
        Assert.NotNull(loaded);
        Assert.Equal(1250.5m, loaded.Amount);
        Assert.Equal(PaymentStatus.Pending, loaded.Status);
        Assert.Equal("Thandi", loaded.CreatedByName);
        Assert.Null(loaded.ProviderReference);
        Assert.Null(loaded.CompletedAt);
    }

    [DynamoDbFact]
    public async Task SetProviderDetailsAsync_Existing_CanThenBeFoundByProviderReference()
    {
        var payment = NewPayment();
        await _repository.AddAsync(payment, default);
        var reference = $"ref-{Guid.NewGuid():N}";

        await _repository.SetProviderDetailsAsync(payment.Id, reference, "https://bank.example/approve", DateTime.UtcNow, default);

        var found = await _repository.GetByProviderReferenceAsync(reference, default);
        Assert.Equal(payment.Id, found!.Id);
        Assert.Equal("https://bank.example/approve", found.RedirectUrl);
    }

    [DynamoDbFact]
    public async Task GetByProviderReferenceAsync_Unknown_ReturnsNull()
    {
        Assert.Null(await _repository.GetByProviderReferenceAsync($"missing-{Guid.NewGuid():N}", default));
    }

    [DynamoDbFact]
    public async Task TryCompleteAsync_Pending_SettlesOnceAndIgnoresALaterDifferentResult()
    {
        var payment = NewPayment();
        await _repository.AddAsync(payment, default);
        var at = new DateTime(2026, 12, 2, 9, 0, 0, DateTimeKind.Utc);

        var first = await _repository.TryCompleteAsync(payment.Id, PaymentStatus.Succeeded, null, at, default);
        var second = await _repository.TryCompleteAsync(payment.Id, PaymentStatus.Failed, "late", at.AddMinutes(1), default);

        Assert.True(first);
        Assert.False(second);
        var loaded = await _repository.GetByIdAsync(payment.Id, default);
        Assert.Equal(PaymentStatus.Succeeded, loaded!.Status);
        Assert.Equal(at, loaded.CompletedAt);
        Assert.Null(loaded.FailureReason);
    }

    [DynamoDbFact]
    public async Task TryCompleteAsync_MissingPayment_ReturnsFalseAndCreatesNothing()
    {
        var id = Guid.NewGuid();

        Assert.False(await _repository.TryCompleteAsync(id, PaymentStatus.Succeeded, null, DateTime.UtcNow, default));
        Assert.Null(await _repository.GetByIdAsync(id, default));
    }

    [DynamoDbFact]
    public async Task TryCompleteAsync_Failed_StoresTheReason()
    {
        var payment = NewPayment();
        await _repository.AddAsync(payment, default);

        await _repository.TryCompleteAsync(payment.Id, PaymentStatus.Failed, "Insufficient funds", DateTime.UtcNow, default);

        Assert.Equal("Insufficient funds", (await _repository.GetByIdAsync(payment.Id, default))!.FailureReason);
    }

    [DynamoDbFact]
    public async Task GetRecentAsync_SeveralPayments_ReturnsNewestFirst()
    {
        var future = DateTime.UtcNow.AddYears(5);
        var older = NewPayment(future);
        var newer = NewPayment(future.AddMinutes(1));
        await _repository.AddAsync(older, default);
        await _repository.AddAsync(newer, default);

        // Earlier runs leave future-dated rows behind, so compare positions instead of expecting exactly these two.
        var ids = (await _repository.GetRecentAsync(500, default)).Select(p => p.Id).ToList();

        Assert.True(ids.IndexOf(newer.Id) >= 0 && ids.IndexOf(newer.Id) < ids.IndexOf(older.Id));
    }
}
