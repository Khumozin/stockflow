using StockFlow.Inventory.Application.DTOs;
using StockFlow.Inventory.Domain.Entities;

namespace StockFlow.Inventory.Application.Mappings;

public static class SupplierMappings
{
    public static SupplierDTO ToDTO(this Supplier supplier) => new()
    {
        Id = supplier.Id,
        Name = supplier.Name,
        ContactName = supplier.ContactName,
        Email = supplier.Email,
        Phone = supplier.Phone,
        Address = supplier.Address,
        CreatedAt = supplier.CreatedAt,
        UpdatedAt = supplier.UpdatedAt,
    };

    public static Supplier ToEntity(this CreateSupplierDTO dto) => new()
    {
        Name = dto.Name.Trim(),
        ContactName = dto.ContactName.Trim(),
        Email = dto.Email.Trim(),
        Phone = dto.Phone.Trim(),
        Address = dto.Address.Trim(),
    };

    /// <summary>Copies the editable fields onto an existing supplier, leaving identity and CreatedAt alone.</summary>
    public static void ApplyTo(this UpdateSupplierDTO dto, Supplier supplier)
    {
        supplier.Name = dto.Name.Trim();
        supplier.ContactName = dto.ContactName.Trim();
        supplier.Email = dto.Email.Trim();
        supplier.Phone = dto.Phone.Trim();
        supplier.Address = dto.Address.Trim();
    }
}
