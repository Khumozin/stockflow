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
        return Ok(movementsTask.Result.Select(m => StockMovementResponse.From(m, products)).ToList());
    }
}
