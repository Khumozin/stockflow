using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StockFlow.Inventory.API.Middlewares;
using StockFlow.Inventory.API.Security;
using StockFlow.Inventory.Application.DTOs;
using StockFlow.Inventory.Application.Features.Commands.Requests;
using StockFlow.Inventory.Application.Features.Queries.Requests;
using StockFlow.Inventory.Application.Responses;

namespace StockFlow.Inventory.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Policy = Policies.StaffOrAdmin)]
public class SuppliersController : ControllerBase
{
    private readonly IMediator _mediator;

    public SuppliersController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet]
    public async Task<ActionResult<List<SupplierDTO>>> Get()
    {
        return Ok(await _mediator.Send(new GetSupplierListRequest()));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<SupplierDTO>> Get(Guid id)
    {
        return Ok(await _mediator.Send(new GetSupplierDetailRequest { Id = id }));
    }

    [HttpPost]
    [Authorize(Policy = Policies.AdminOnly)]
    public async Task<ActionResult<BaseCommandResponse>> Post([FromBody] CreateSupplierDTO supplier)
    {
        var response = await _mediator.Send(new CreateSupplierCommand { CreateSupplierDto = supplier });
        if (!response.Success)
        {
            return BadRequest(new ErrorDetails
            {
                ErrorType = "ValidationException",
                ErrorMessage = response.Message,
                Errors = response.Errors,
            });
        }

        return CreatedAtAction(nameof(Get), new { id = response.Id }, response);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = Policies.AdminOnly)]
    public async Task<IActionResult> Put(Guid id, [FromBody] UpdateSupplierDTO supplier)
    {
        supplier.Id = id;
        await _mediator.Send(new UpdateSupplierCommand { UpdateSupplierDto = supplier });
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Policy = Policies.AdminOnly)]
    public async Task<IActionResult> Delete(Guid id)
    {
        await _mediator.Send(new DeleteSupplierCommand { Id = id });
        return NoContent();
    }
}
