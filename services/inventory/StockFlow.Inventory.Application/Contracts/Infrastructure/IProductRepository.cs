using StockFlow.Inventory.Domain.Entities;

namespace StockFlow.Inventory.Application.Contracts.Infrastructure;

public interface IProductRepository
{
    Task<IReadOnlyList<Product>> GetAllAsync(CancellationToken cancellationToken);

    Task<Product?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    Task<bool> AnyForSupplierAsync(Guid supplierId, CancellationToken cancellationToken);

    /// <summary>
    /// Saves the product and reserves its SKU atomically, together with the initial stock movement when given.
    /// </summary>
    /// <exception cref="Exceptions.ConflictException">The SKU is already in use.</exception>
    Task AddAsync(Product product, StockMovement? initialMovement, CancellationToken cancellationToken);

    /// <summary>Updates only the editable fields so concurrent stock changes are never overwritten.</summary>
    /// <returns>False when the product does not exist.</returns>
    Task<bool> UpdateAsync(Product product, CancellationToken cancellationToken);

    /// <summary>Stores the image key without touching any other field.</summary>
    /// <returns>The previous key, or null when the product does not exist.</returns>
    Task<ImageKeyChange?> SetImageKeyAsync(Guid id, string imageKey, DateTime updatedAt, CancellationToken cancellationToken);

    /// <summary>Deletes the product and releases its SKU.</summary>
    /// <returns>False when the product does not exist.</returns>
    Task<bool> DeleteAsync(Product product, CancellationToken cancellationToken);
}
