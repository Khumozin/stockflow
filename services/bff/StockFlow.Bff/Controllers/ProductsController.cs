using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StockFlow.Bff.Clients;
using StockFlow.Bff.Models;
using StockFlow.Bff.Security;

namespace StockFlow.Bff.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Policy = CognitoAuthenticationExtensions.StaffOrAdmin)]
public class ProductsController : ControllerBase
{
    private readonly IInventoryClient _inventory;

    public ProductsController(IInventoryClient inventory)
    {
        _inventory = inventory;
    }

    /// <summary>Lists products with their supplier names. Products and suppliers are fetched in parallel.</summary>
    [HttpGet]
    public async Task<ActionResult<List<ProductResponse>>> Get(CancellationToken ct)
    {
        var productsTask = _inventory.GetProductsAsync(ct);
        var suppliersTask = _inventory.GetSuppliersAsync(ct);
        await Task.WhenAll(productsTask, suppliersTask);

        var names = suppliersTask.Result.ToDictionary(s => s.Id, s => s.Name);
        return Ok(productsTask.Result.Select(p => ToResponse(p, names)).ToList());
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ProductResponse>> Get(Guid id, CancellationToken ct)
    {
        var product = await _inventory.GetProductAsync(id, ct);
        var suppliers = await _inventory.GetSuppliersAsync(ct);
        return Ok(ToResponse(product, suppliers.ToDictionary(s => s.Id, s => s.Name)));
    }

    [HttpPost]
    [Authorize(Policy = CognitoAuthenticationExtensions.AdminOnly)]
    public async Task<ActionResult<CommandResponse>> Post([FromBody] CreateProductRequest request, CancellationToken ct)
    {
        var response = await _inventory.CreateProductAsync(request, ct);
        return CreatedAtAction(nameof(Get), new { id = response.Id }, response);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = CognitoAuthenticationExtensions.AdminOnly)]
    public async Task<IActionResult> Put(Guid id, [FromBody] UpdateProductRequest request, CancellationToken ct)
    {
        await _inventory.UpdateProductAsync(id, request, ct);
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Policy = CognitoAuthenticationExtensions.AdminOnly)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await _inventory.DeleteProductAsync(id, ct);
        return NoContent();
    }

    /// <summary>Returns a presigned S3 URL. The browser uploads the file straight to S3; it never passes through here.</summary>
    [HttpPost("{id:guid}/image/upload-url")]
    [Authorize(Policy = CognitoAuthenticationExtensions.AdminOnly)]
    public async Task<ActionResult<ImageUploadUrlResponse>> PostImageUploadUrl(Guid id, [FromBody] ImageUploadRequest request, CancellationToken ct) =>
        Ok(await _inventory.CreateProductImageUploadUrlAsync(id, request, ct));

    [HttpPut("{id:guid}/image")]
    [Authorize(Policy = CognitoAuthenticationExtensions.AdminOnly)]
    public async Task<IActionResult> PutImage(Guid id, [FromBody] ConfirmImageRequest request, CancellationToken ct)
    {
        await _inventory.ConfirmProductImageAsync(id, request, ct);
        return NoContent();
    }

    private static ProductResponse ToResponse(InventoryProduct product, IReadOnlyDictionary<Guid, string> supplierNames) => new()
    {
        Id = product.Id,
        Name = product.Name,
        Sku = product.Sku,
        Description = product.Description,
        UnitPrice = product.UnitPrice,
        Quantity = product.Quantity,
        ReorderLevel = product.ReorderLevel,
        SupplierId = product.SupplierId,
        SupplierName = supplierNames.GetValueOrDefault(product.SupplierId, "Unknown supplier"),
        ImageUrl = product.ImageUrl,
        CreatedAt = product.CreatedAt,
        UpdatedAt = product.UpdatedAt,
    };
}
