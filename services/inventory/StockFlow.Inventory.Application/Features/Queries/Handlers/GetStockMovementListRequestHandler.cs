using MediatR;
using StockFlow.Inventory.Application.Contracts.Infrastructure;
using StockFlow.Inventory.Application.DTOs;
using StockFlow.Inventory.Application.Features.Queries.Requests;
using StockFlow.Inventory.Application.Mappings;

namespace StockFlow.Inventory.Application.Features.Queries.Handlers;

public class GetStockMovementListRequestHandler : IRequestHandler<GetStockMovementListRequest, List<StockMovementDTO>>
{
    private const int MaxLimit = 500;

    private readonly IStockMovementRepository _movementRepository;

    public GetStockMovementListRequestHandler(IStockMovementRepository movementRepository)
    {
        _movementRepository = movementRepository;
    }

    public async Task<List<StockMovementDTO>> Handle(GetStockMovementListRequest request, CancellationToken cancellationToken)
    {
        var limit = Math.Clamp(request.Limit, 1, MaxLimit);
        var movements = request.ProductId is { } productId
            ? await _movementRepository.GetForProductAsync(productId, limit, cancellationToken)
            : await _movementRepository.GetRecentAsync(limit, cancellationToken);

        return movements.Select(m => m.ToDTO()).ToList();
    }
}
