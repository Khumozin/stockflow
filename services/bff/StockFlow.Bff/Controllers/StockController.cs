using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StockFlow.Bff.Clients;
using StockFlow.Bff.Models;
using StockFlow.Bff.Security;

namespace StockFlow.Bff.Controllers;

[ApiController]
[Route("api")]
[Authorize(Policy = CognitoAuthenticationExtensions.StaffOrAdmin)]
public class StockController : ControllerBase
{
    private readonly IInventoryClient _inventory;

    public StockController(IInventoryClient inventory)
    {
        _inventory = inventory;
    }

    /// <summary>Records a stock increase or decrease. Inventory decides who may do which and enforces the rules.</summary>
    [HttpPost("products/{id:guid}/stock-adjustments")]
    public async Task<ActionResult<InventoryStockMovement>> PostAdjustment(Guid id, [FromBody] StockAdjustmentRequest request, CancellationToken ct) =>
        Ok(await _inventory.AdjustStockAsync(id, request, ct));

    /// <summary>Movement history, newest first, optionally for one product. Product names are added from the product list.</summary>
    [HttpGet("stock-movements")]
    public async Task<ActionResult<List<StockMovementResponse>>> GetMovements([FromQuery] Guid? productId, [FromQuery] int limit = 200, CancellationToken ct = default)
    {
        var movementsTask = _inventory.GetStockMovementsAsync(productId, limit, ct);
        var productsTask = _inventory.GetProductsAsync(ct);
        await Task.WhenAll(movementsTask, productsTask);

        var products = productsTask.Result.ToDictionary(p => p.Id);
        return Ok(movementsTask.Result.Select(m => new StockMovementResponse
        {
            Id = m.Id,
            ProductId = m.ProductId,
            Type = m.Type,
            Quantity = m.Quantity,
            QuantityAfter = m.QuantityAfter,
            Reason = m.Reason,
            CreatedByName = m.CreatedByName,
            CreatedAt = m.CreatedAt,
            ProductName = products.TryGetValue(m.ProductId, out var p) ? p.Name : "Deleted product",
            Sku = products.TryGetValue(m.ProductId, out var q) ? q.Sku : string.Empty,
        }).ToList());
    }
}
