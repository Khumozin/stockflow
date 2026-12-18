using MediatR;
using Microsoft.Extensions.Logging;
using StockFlow.Payment.Application.Contracts.Infrastructure;
using StockFlow.Payment.Application.Features.Commands.Requests;

namespace StockFlow.Payment.Application.Features.Commands.Handlers;

/// <summary>
/// Handles a provider webhook. The signature must verify. The body is only used to find the payment: the
/// status itself is fetched from the provider, so a forged or replayed body cannot mark anything paid.
/// Safe to deliver any number of times.
/// </summary>
public class ProcessPaymentWebhookCommandHandler : IRequestHandler<ProcessPaymentWebhookCommand, bool>
{
    private readonly IPaymentRepository _repository;
    private readonly IPaymentProvider _provider;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<ProcessPaymentWebhookCommandHandler> _logger;

    public ProcessPaymentWebhookCommandHandler(
        IPaymentRepository repository,
        IPaymentProvider provider,
        TimeProvider timeProvider,
        ILogger<ProcessPaymentWebhookCommandHandler> logger)
    {
        _repository = repository;
        _provider = provider;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    /// <returns>False when the signature did not verify (the caller should answer 400); true otherwise.</returns>
    public async Task<bool> Handle(ProcessPaymentWebhookCommand request, CancellationToken cancellationToken)
    {
        var webhook = _provider.VerifyWebhook(request.RawBody, request.Headers);
        if (webhook is null)
        {
            _logger.LogWarning("Rejected a webhook that failed signature verification");
            return false;
        }

        var payment = await _repository.GetByProviderReferenceAsync(webhook.Reference, cancellationToken);
        if (payment is null)
        {
            // Not ours (or not recorded yet). Acknowledge so the provider does not retry forever.
            _logger.LogInformation("Webhook {EventId} refers to an unknown payment reference", webhook.EventId);
            return true;
        }

        await PaymentSettlement.SettleAsync(payment, _provider, _repository, _timeProvider, _logger, cancellationToken);
        return true;
    }
}
