using StockFlow.Inventory.Domain.Entities;

namespace StockFlow.Inventory.Application.Contracts.Infrastructure;

public interface IStockMovementRepository
{
    /// <summary>Movements for one product, newest first.</summary>
    Task<IReadOnlyList<StockMovement>> GetForProductAsync(Guid productId, int limit, CancellationToken cancellationToken);

    /// <summary>Movements across all products, newest first.</summary>
    Task<IReadOnlyList<StockMovement>> GetRecentAsync(int limit, CancellationToken cancellationToken);
}
