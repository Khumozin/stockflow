using MediatR;
using Microsoft.Extensions.Logging;
using StockFlow.Payment.Application.Contracts.Identity;
using StockFlow.Payment.Application.Contracts.Infrastructure;
using StockFlow.Payment.Application.DTOs;
using StockFlow.Payment.Application.DTOs.Validators;
using StockFlow.Payment.Application.Exceptions;
using StockFlow.Payment.Application.Features.Commands.Requests;
using StockFlow.Payment.Application.Mappings;
using StockFlow.Payment.Domain.Entities;

namespace StockFlow.Payment.Application.Features.Commands.Handlers;

public class InitiatePaymentCommandHandler : IRequestHandler<InitiatePaymentCommand, PaymentDTO>
{
    private readonly IPaymentRepository _repository;
    private readonly IPaymentProvider _provider;
    private readonly ICurrentUser _currentUser;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<InitiatePaymentCommandHandler> _logger;

    public InitiatePaymentCommandHandler(
        IPaymentRepository repository,
        IPaymentProvider provider,
        ICurrentUser currentUser,
        TimeProvider timeProvider,
        ILogger<InitiatePaymentCommandHandler> logger)
    {
        _repository = repository;
        _provider = provider;
        _currentUser = currentUser;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public async Task<PaymentDTO> Handle(InitiatePaymentCommand request, CancellationToken cancellationToken)
    {
        var dto = request.InitiatePaymentDto;
        var validationResult = await new InitiatePaymentDTOValidator().ValidateAsync(dto, cancellationToken);
        if (!validationResult.IsValid)
        {
            throw new ValidationException(validationResult);
        }

        var now = _timeProvider.GetUtcNow().UtcDateTime;
        var payment = new SupplierPayment
        {
            Id = Guid.NewGuid(),
            SupplierId = dto.SupplierId,
            SupplierName = dto.SupplierName.Trim(),
            InvoiceReference = dto.InvoiceReference.Trim(),
            Amount = dto.Amount,
            Status = PaymentStatus.Pending,
            Provider = _provider.Name,
            CreatedBy = _currentUser.UserId,
            CreatedByName = _currentUser.UserName,
            CreatedAt = now,
            UpdatedAt = now,
        };

        // The record exists before the provider is called, so a crash mid-way never loses track of an attempt.
        await _repository.AddAsync(payment, cancellationToken);

        try
        {
            var initiated = await _provider.InitiateAsync(
                new PaymentInitiation(payment.Id, payment.Amount, payment.InvoiceReference, payment.SupplierName),
                cancellationToken);

            payment.ProviderReference = initiated.Reference;
            payment.RedirectUrl = initiated.RedirectUrl;
            await _repository.SetProviderDetailsAsync(payment.Id, initiated.Reference, initiated.RedirectUrl, now, cancellationToken);
        }
        catch (Exception ex) when (ex is HttpRequestException or InvalidOperationException)
        {
            // Keep the attempt in history as Failed instead of leaving a Pending payment that can never complete.
            _logger.LogError(ex, "{Provider} rejected or could not start payment {PaymentId}", _provider.Name, payment.Id);
            const string reason = "The payment provider could not start this payment. Please try again.";
            await _repository.TryCompleteAsync(payment.Id, PaymentStatus.Failed, reason, now, cancellationToken);
            payment.Status = PaymentStatus.Failed;
            payment.FailureReason = reason;
            payment.CompletedAt = now;
        }

        return payment.ToDTO();
    }
}
