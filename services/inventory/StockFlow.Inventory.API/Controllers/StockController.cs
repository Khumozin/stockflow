using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StockFlow.Inventory.API.Security;
using StockFlow.Inventory.Application.DTOs;
using StockFlow.Inventory.Application.Features.Commands.Requests;
using StockFlow.Inventory.Application.Features.Queries.Requests;

namespace StockFlow.Inventory.API.Controllers;

[ApiController]
[Route("api")]
[Authorize(Policy = Policies.StaffOrAdmin)]
public class StockController : ControllerBase
{
    private readonly IMediator _mediator;

    public StockController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpPost("products/{id:guid}/stock-adjustments")]
    public async Task<ActionResult<StockMovementDTO>> PostAdjustment(Guid id, [FromBody] AdjustStockDTO adjustment)
    {
        adjustment.ProductId = id;
        return Ok(await _mediator.Send(new AdjustStockCommand { AdjustStockDto = adjustment }));
    }

    [HttpGet("stock-movements")]
    public async Task<ActionResult<List<StockMovementDTO>>> GetMovements([FromQuery] Guid? productId, [FromQuery] int limit = 200)
    {
        return Ok(await _mediator.Send(new GetStockMovementListRequest { ProductId = productId, Limit = limit }));
    }
}
