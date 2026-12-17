using System.ComponentModel.DataAnnotations;

namespace StockFlow.Bff.Models;

/// <summary>Product as the frontend sees it: the Inventory product plus the supplier's name.</summary>
public class ProductResponse
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Sku { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal UnitPrice { get; set; }
    public int Quantity { get; set; }
    public int ReorderLevel { get; set; }
    public Guid SupplierId { get; set; }
    public string SupplierName { get; set; } = string.Empty;
    public string? ImageUrl { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class InventoryProduct
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Sku { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal UnitPrice { get; set; }
    public int Quantity { get; set; }
    public int ReorderLevel { get; set; }
    public Guid SupplierId { get; set; }
    public string? ImageUrl { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class UpdateProductRequest
{
    [Required(ErrorMessage = "Name is required.")]
    [StringLength(100, ErrorMessage = "Name must not exceed 100 characters.")]
    public string Name { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "Description must not exceed 500 characters.")]
    public string Description { get; set; } = string.Empty;

    [Range(0, 10_000_000, ErrorMessage = "Unit Price must be between 0 and 10000000.")]
    public decimal UnitPrice { get; set; }

    [Range(0, int.MaxValue, ErrorMessage = "Reorder Level must not be negative.")]
    public int ReorderLevel { get; set; }

    [Required(ErrorMessage = "Supplier is required.")]
    public Guid? SupplierId { get; set; }
}

public class CreateProductRequest : UpdateProductRequest
{
    [Required(ErrorMessage = "SKU is required.")]
    [StringLength(40, ErrorMessage = "SKU must not exceed 40 characters.")]
    [RegularExpression("^[A-Za-z0-9._-]+$", ErrorMessage = "SKU may only contain letters, numbers, dots, dashes and underscores.")]
    public string Sku { get; set; } = string.Empty;

    [Range(0, int.MaxValue, ErrorMessage = "Quantity must not be negative.")]
    public int Quantity { get; set; }
}

public class ImageUploadRequest
{
    [Required(ErrorMessage = "Content Type is required.")]
    public string ContentType { get; set; } = string.Empty;

    [Range(1, 2 * 1024 * 1024, ErrorMessage = "Size must be between 1 byte and 2 MB.")]
    public long SizeBytes { get; set; }
}

public class ImageUploadUrlResponse
{
    public string UploadUrl { get; set; } = string.Empty;
    public string ObjectKey { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
}

public class ConfirmImageRequest
{
    [Required(ErrorMessage = "Object Key is required.")]
    [StringLength(300, ErrorMessage = "Object Key must not exceed 300 characters.")]
    public string ObjectKey { get; set; } = string.Empty;
}
