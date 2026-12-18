using MediatR;
using Microsoft.Extensions.Logging;
using StockFlow.Payment.Application.Contracts.Infrastructure;
using StockFlow.Payment.Application.DTOs;
using StockFlow.Payment.Application.Exceptions;
using StockFlow.Payment.Application.Features.Commands.Requests;
using StockFlow.Payment.Application.Mappings;
using StockFlow.Payment.Domain.Entities;

namespace StockFlow.Payment.Application.Features.Commands.Handlers;

/// <summary>
/// Checks a payment with the provider. This is how the browser's "I've paid" return is handled:
/// the redirect only prompts the check, the provider's answer decides the status.
/// </summary>
public class RefreshPaymentStatusCommandHandler : IRequestHandler<RefreshPaymentStatusCommand, PaymentDTO>
{
    private readonly IPaymentRepository _repository;
    private readonly IPaymentProvider _provider;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<RefreshPaymentStatusCommandHandler> _logger;

    public RefreshPaymentStatusCommandHandler(
        IPaymentRepository repository,
        IPaymentProvider provider,
        TimeProvider timeProvider,
        ILogger<RefreshPaymentStatusCommandHandler> logger)
    {
        _repository = repository;
        _provider = provider;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public async Task<PaymentDTO> Handle(RefreshPaymentStatusCommand request, CancellationToken cancellationToken)
    {
        var payment = await _repository.GetByIdAsync(request.PaymentId, cancellationToken)
            ?? throw new NotFoundException(nameof(SupplierPayment), request.PaymentId);

        var settled = await PaymentSettlement.SettleAsync(payment, _provider, _repository, _timeProvider, _logger, cancellationToken);
        return settled.ToDTO();
    }
}
