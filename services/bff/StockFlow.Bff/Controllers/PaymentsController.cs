using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StockFlow.Bff.Clients;
using StockFlow.Bff.Models;
using StockFlow.Bff.Security;

namespace StockFlow.Bff.Controllers;

/// <summary>
/// Payments are Admin-only. Stitch's webhook does not come through here: the ingress sends
/// <c>/webhooks/stitch</c> straight to the Payment service, which verifies its signature.
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Authorize(Policy = CognitoAuthenticationExtensions.AdminOnly)]
public class PaymentsController : ControllerBase
{
    private readonly IPaymentClient _payments;
    private readonly IInventoryClient _inventory;

    public PaymentsController(IPaymentClient payments, IInventoryClient inventory)
    {
        _payments = payments;
        _inventory = inventory;
    }

    [HttpGet]
    public async Task<ActionResult<List<PaymentResponse>>> Get(CancellationToken ct) =>
        Ok(await _payments.GetPaymentsAsync(ct));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<PaymentResponse>> Get(Guid id, CancellationToken ct) =>
        Ok(await _payments.GetPaymentAsync(id, ct));

    /// <summary>Looks the supplier up (so a payment cannot name a supplier that does not exist) and starts the payment.</summary>
    [HttpPost]
    public async Task<ActionResult<PaymentResponse>> Post([FromBody] InitiatePaymentRequest request, CancellationToken ct)
    {
        var supplier = await _inventory.GetSupplierAsync(request.SupplierId!.Value, ct);
        var payment = await _payments.InitiatePaymentAsync(
            new InitiatePaymentBody
            {
                SupplierId = supplier.Id,
                SupplierName = supplier.Name,
                InvoiceReference = request.InvoiceReference,
                Amount = request.Amount,
            },
            ct);
        return CreatedAtAction(nameof(Get), new { id = payment.Id }, payment);
    }

    /// <summary>Re-checks a payment with the provider. The browser calls this when the payer returns, and while a payment is pending.</summary>
    [HttpPost("{id:guid}/refresh")]
    public async Task<ActionResult<PaymentResponse>> Refresh(Guid id, CancellationToken ct) =>
        Ok(await _payments.RefreshPaymentAsync(id, ct));
}
