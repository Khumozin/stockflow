using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StockFlow.Payment.Application.Exceptions;
using StockFlow.Payment.Application.Features.Commands.Requests;

namespace StockFlow.Payment.API.Controllers;

[ApiController]
[Route("webhooks")]
public class WebhooksController : ControllerBase
{
    private readonly IMediator _mediator;

    public WebhooksController(IMediator mediator)
    {
        _mediator = mediator;
    }

    /// <summary>
    /// Receives Stitch webhooks. Anonymous on purpose: Stitch cannot hold our tokens, so the request is
    /// authenticated by its signature instead, checked against the raw body before anything is parsed.
    /// </summary>
    [RequestSizeLimit(65_536)]
    [HttpPost("stitch")]
    [AllowAnonymous]
    public async Task<IActionResult> Stitch()
    {
        using var reader = new StreamReader(Request.Body);
        var rawBody = await reader.ReadToEndAsync();
        var headers = Request.Headers.ToDictionary(h => h.Key, h => h.Value.ToString(), StringComparer.OrdinalIgnoreCase);

        var accepted = await _mediator.Send(new ProcessPaymentWebhookCommand { RawBody = rawBody, Headers = headers });
        return accepted ? Ok() : throw new BadRequestException("Webhook signature is invalid.");
    }
}
