using Inventory.Tests.Support;
using NSubstitute;
using StockFlow.Inventory.Application.Contracts.Identity;
using StockFlow.Inventory.Application.Contracts.Infrastructure;
using StockFlow.Inventory.Application.DTOs;
using StockFlow.Inventory.Application.Exceptions;
using StockFlow.Inventory.Application.Features.Commands.Handlers;
using StockFlow.Inventory.Application.Features.Commands.Requests;
using StockFlow.Inventory.Domain.Entities;

namespace Inventory.Tests.Stock;

public class AdjustStockHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 17, 10, 0, 0, TimeSpan.Zero);
    private static readonly Guid ProductId = Guid.NewGuid();

    private readonly IProductRepository _products = Substitute.For<IProductRepository>();
    private readonly ICurrentUser _user = Substitute.For<ICurrentUser>();

    public AdjustStockHandlerTests()
    {
        _user.UserId.Returns("user-42");
        _user.UserName.Returns("Thandi");
        _user.IsAdmin.Returns(true);
        _products.GetByIdAsync(ProductId, Arg.Any<CancellationToken>())
            .Returns(new Product { Id = ProductId, Name = "Widget", Quantity = 10 });
    }

    private AdjustStockCommandHandler CreateHandler() => new(_products, _user, new FixedTimeProvider(Now));

    private static AdjustStockCommand Command(string type, int quantity, string reason = "Cycle count") => new()
    {
        AdjustStockDto = new AdjustStockDTO { ProductId = ProductId, Type = type, Quantity = quantity, Reason = reason },
    };

    [Fact]
    public async Task AdjustStock_AdminIncrease_WritesNewQuantityAndMovement()
    {
        var result = await CreateHandler().Handle(Command("Increase", 5), default);

        Assert.Equal(15, result.QuantityAfter);
        Assert.Equal("Thandi", result.CreatedByName);
        await _products.Received(1).AdjustStockAsync(
            ProductId,
            10,
            15,
            Now.UtcDateTime,
            Arg.Is<StockMovement>(m => m.Type == StockMovementType.Increase && m.Quantity == 5 && m.CreatedBy == "user-42" && m.Reason == "Cycle count"),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task AdjustStock_StaffDecrease_Succeeds()
    {
        _user.IsAdmin.Returns(false);

        var result = await CreateHandler().Handle(Command("Decrease", 4), default);

        Assert.Equal(6, result.QuantityAfter);
    }

    [Fact]
    public async Task AdjustStock_StaffIncrease_ThrowsForbiddenAndWritesNothing()
    {
        _user.IsAdmin.Returns(false);

        await Assert.ThrowsAsync<ForbiddenException>(() => CreateHandler().Handle(Command("Increase", 1), default));

        await _products.DidNotReceiveWithAnyArgs().AdjustStockAsync(default, default, default, default, default!, default);
    }

    [Fact]
    public async Task AdjustStock_DecreaseBelowZero_ThrowsBadRequest()
    {
        var ex = await Assert.ThrowsAsync<BadRequestException>(() => CreateHandler().Handle(Command("Decrease", 11), default));

        Assert.Contains("only 10 in stock", ex.Message);
    }

    [Theory]
    [InlineData("Sideways", 1, "reason")]
    [InlineData("Increase", 0, "reason")]
    [InlineData("Increase", -3, "reason")]
    [InlineData("Increase", 1, "")]
    public async Task AdjustStock_InvalidInput_ThrowsValidationException(string type, int quantity, string reason)
    {
        await Assert.ThrowsAsync<ValidationException>(() => CreateHandler().Handle(Command(type, quantity, reason), default));
    }

    [Fact]
    public async Task AdjustStock_UnknownProduct_ThrowsNotFound()
    {
        _products.GetByIdAsync(ProductId, Arg.Any<CancellationToken>()).Returns((Product?)null);

        await Assert.ThrowsAsync<NotFoundException>(() => CreateHandler().Handle(Command("Increase", 1), default));
    }

    [Fact]
    public async Task AdjustStock_ConflictThenSuccess_RereadsQuantityAndRetries()
    {
        _products.GetByIdAsync(ProductId, Arg.Any<CancellationToken>()).Returns(
            new Product { Id = ProductId, Quantity = 10 },
            new Product { Id = ProductId, Quantity = 7 });
        _products.AdjustStockAsync(ProductId, 10, Arg.Any<int>(), Arg.Any<DateTime>(), Arg.Any<StockMovement>(), Arg.Any<CancellationToken>())
            .Returns(_ => Task.FromException(new ConflictException("stale")));

        var result = await CreateHandler().Handle(Command("Decrease", 2), default);

        Assert.Equal(5, result.QuantityAfter);
        await _products.Received(1).AdjustStockAsync(ProductId, 7, 5, Arg.Any<DateTime>(), Arg.Any<StockMovement>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task AdjustStock_ConflictEveryAttempt_ThrowsConflictAfterThreeAttempts()
    {
        _products.AdjustStockAsync(default, default, default, default, default!, default)
            .ReturnsForAnyArgs(_ => Task.FromException(new ConflictException("stale")));

        await Assert.ThrowsAsync<ConflictException>(() => CreateHandler().Handle(Command("Increase", 1), default));

        await _products.ReceivedWithAnyArgs(3).AdjustStockAsync(default, default, default, default, default!, default);
    }
}
