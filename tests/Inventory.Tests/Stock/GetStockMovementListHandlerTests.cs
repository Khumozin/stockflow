using NSubstitute;
using StockFlow.Inventory.Application.Contracts.Infrastructure;
using StockFlow.Inventory.Application.Features.Queries.Handlers;
using StockFlow.Inventory.Application.Features.Queries.Requests;
using StockFlow.Inventory.Domain.Entities;

namespace Inventory.Tests.Stock;

public class GetStockMovementListHandlerTests
{
    private readonly IStockMovementRepository _movements = Substitute.For<IStockMovementRepository>();

    [Fact]
    public async Task GetStockMovementList_WithProductId_QueriesThatProduct()
    {
        var productId = Guid.NewGuid();
        _movements.GetForProductAsync(productId, 50, Arg.Any<CancellationToken>())
            .Returns(new[] { new StockMovement { ProductId = productId, Type = StockMovementType.Decrease, Quantity = 2 } });

        var result = await new GetStockMovementListRequestHandler(_movements)
            .Handle(new GetStockMovementListRequest { ProductId = productId, Limit = 50 }, default);

        Assert.Equal("Decrease", Assert.Single(result).Type);
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(100000, 500)]
    public async Task GetStockMovementList_NoProductId_ClampsLimit(int requested, int expected)
    {
        _movements.GetRecentAsync(Arg.Any<int>(), Arg.Any<CancellationToken>()).Returns(Array.Empty<StockMovement>());

        await new GetStockMovementListRequestHandler(_movements).Handle(new GetStockMovementListRequest { Limit = requested }, default);

        await _movements.Received(1).GetRecentAsync(expected, Arg.Any<CancellationToken>());
    }
}
