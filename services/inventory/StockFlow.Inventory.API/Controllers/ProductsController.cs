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
public class ProductsController : ControllerBase
{
    private readonly IMediator _mediator;

    public ProductsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet]
    public async Task<ActionResult<List<ProductDTO>>> Get()
    {
        return Ok(await _mediator.Send(new GetProductListRequest()));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ProductDTO>> Get(Guid id)
    {
        return Ok(await _mediator.Send(new GetProductDetailRequest { Id = id }));
    }

    [HttpPost]
    [Authorize(Policy = Policies.AdminOnly)]
    public async Task<ActionResult<BaseCommandResponse>> Post([FromBody] CreateProductDTO product)
    {
        var response = await _mediator.Send(new CreateProductCommand { CreateProductDto = product });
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
    public async Task<IActionResult> Put(Guid id, [FromBody] UpdateProductDTO product)
    {
        product.Id = id;
        await _mediator.Send(new UpdateProductCommand { UpdateProductDto = product });
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Policy = Policies.AdminOnly)]
    public async Task<IActionResult> Delete(Guid id)
    {
        await _mediator.Send(new DeleteProductCommand { Id = id });
        return NoContent();
    }

    [HttpPost("{id:guid}/image/upload-url")]
    [Authorize(Policy = Policies.AdminOnly)]
    public async Task<ActionResult<ImageUploadUrlDTO>> PostImageUploadUrl(Guid id, [FromBody] ImageUploadRequestDTO request)
    {
        return Ok(await _mediator.Send(new CreateProductImageUploadUrlCommand { ProductId = id, ImageUploadRequestDto = request }));
    }

    [HttpPut("{id:guid}/image")]
    [Authorize(Policy = Policies.AdminOnly)]
    public async Task<IActionResult> PutImage(Guid id, [FromBody] ConfirmProductImageDTO request)
    {
        await _mediator.Send(new ConfirmProductImageCommand { ProductId = id, ConfirmProductImageDto = request });
        return NoContent();
    }
}
