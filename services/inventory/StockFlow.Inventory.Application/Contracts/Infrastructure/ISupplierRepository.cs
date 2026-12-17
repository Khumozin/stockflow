using StockFlow.Inventory.Domain.Entities;

namespace StockFlow.Inventory.Application.Contracts.Infrastructure;

public interface ISupplierRepository
{
    Task<IReadOnlyList<Supplier>> GetAllAsync(CancellationToken cancellationToken);

    Task<Supplier?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    Task AddAsync(Supplier supplier, CancellationToken cancellationToken);

    /// <returns>False when the supplier does not exist.</returns>
    Task<bool> UpdateAsync(Supplier supplier, CancellationToken cancellationToken);

    /// <returns>False when the supplier does not exist.</returns>
    Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken);
}
