using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StockFlow.Payment.API.Security;
using StockFlow.Payment.Application.DTOs;
using StockFlow.Payment.Application.Features.Commands.Requests;
using StockFlow.Payment.Application.Features.Queries.Requests;

namespace StockFlow.Payment.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Policy = Policies.AdminOnly)]
public class PaymentsController : ControllerBase
{
    private readonly IMediator _mediator;

    public PaymentsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet]
    public async Task<ActionResult<List<PaymentDTO>>> Get([FromQuery] int limit = 200) =>
        Ok(await _mediator.Send(new GetPaymentListRequest { Limit = limit }));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<PaymentDTO>> Get(Guid id) =>
        Ok(await _mediator.Send(new GetPaymentDetailRequest { Id = id }));

    [HttpPost]
    public async Task<ActionResult<PaymentDTO>> Post([FromBody] InitiatePaymentDTO payment)
    {
        var created = await _mediator.Send(new InitiatePaymentCommand { InitiatePaymentDto = payment });
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
    }

    /// <summary>Asks the provider for the payment's real state. Called when the payer returns from the bank and while a payment is pending.</summary>
    [HttpPost("{id:guid}/refresh")]
    public async Task<ActionResult<PaymentDTO>> Refresh(Guid id) =>
        Ok(await _mediator.Send(new RefreshPaymentStatusCommand { PaymentId = id }));
}
