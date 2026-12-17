using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StockFlow.Bff.Clients;
using StockFlow.Bff.Models;
using StockFlow.Bff.Security;

namespace StockFlow.Bff.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Policy = CognitoAuthenticationExtensions.StaffOrAdmin)]
public class SuppliersController : ControllerBase
{
    private readonly IInventoryClient _inventory;

    public SuppliersController(IInventoryClient inventory)
    {
        _inventory = inventory;
    }

    [HttpGet]
    public async Task<ActionResult<List<SupplierResponse>>> Get(CancellationToken ct) =>
        Ok(await _inventory.GetSuppliersAsync(ct));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<SupplierResponse>> Get(Guid id, CancellationToken ct) =>
        Ok(await _inventory.GetSupplierAsync(id, ct));

    [HttpPost]
    [Authorize(Policy = CognitoAuthenticationExtensions.AdminOnly)]
    public async Task<ActionResult<CommandResponse>> Post([FromBody] SupplierRequest request, CancellationToken ct)
    {
        var response = await _inventory.CreateSupplierAsync(request, ct);
        return CreatedAtAction(nameof(Get), new { id = response.Id }, response);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = CognitoAuthenticationExtensions.AdminOnly)]
    public async Task<IActionResult> Put(Guid id, [FromBody] SupplierRequest request, CancellationToken ct)
    {
        await _inventory.UpdateSupplierAsync(id, request, ct);
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Policy = CognitoAuthenticationExtensions.AdminOnly)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await _inventory.DeleteSupplierAsync(id, ct);
        return NoContent();
    }
}
