using StockFlow.Inventory.Application.DTOs;
using StockFlow.Inventory.Domain.Entities;

namespace StockFlow.Inventory.Application.Mappings;

public static class ProductMappings
{
    public static ProductDTO ToDTO(this Product product, string? imageUrl = null) => new()
    {
        Id = product.Id,
        Name = product.Name,
        Sku = product.Sku,
        Description = product.Description,
        UnitPrice = product.UnitPrice,
        Quantity = product.Quantity,
        ReorderLevel = product.ReorderLevel,
        SupplierId = product.SupplierId,
        ImageUrl = imageUrl,
        CreatedAt = product.CreatedAt,
        UpdatedAt = product.UpdatedAt,
    };

    public static Product ToEntity(this CreateProductDTO dto) => new()
    {
        Name = dto.Name.Trim(),
        Sku = dto.Sku.Trim().ToUpperInvariant(),
        Description = dto.Description.Trim(),
        UnitPrice = dto.UnitPrice,
        Quantity = dto.Quantity,
        ReorderLevel = dto.ReorderLevel,
        SupplierId = dto.SupplierId,
    };

    /// <summary>Copies the editable fields onto an existing product. SKU, quantity and image are left alone.</summary>
    public static void ApplyTo(this UpdateProductDTO dto, Product product)
    {
        product.Name = dto.Name.Trim();
        product.Description = dto.Description.Trim();
        product.UnitPrice = dto.UnitPrice;
        product.ReorderLevel = dto.ReorderLevel;
        product.SupplierId = dto.SupplierId;
    }
}
