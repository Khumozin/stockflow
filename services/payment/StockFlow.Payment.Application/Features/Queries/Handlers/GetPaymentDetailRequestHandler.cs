using MediatR;
using StockFlow.Payment.Application.Contracts.Infrastructure;
using StockFlow.Payment.Application.DTOs;
using StockFlow.Payment.Application.Exceptions;
using StockFlow.Payment.Application.Features.Queries.Requests;
using StockFlow.Payment.Application.Mappings;
using StockFlow.Payment.Domain.Entities;

namespace StockFlow.Payment.Application.Features.Queries.Handlers;

public class GetPaymentDetailRequestHandler : IRequestHandler<GetPaymentDetailRequest, PaymentDTO>
{
    private readonly IPaymentRepository _repository;

    public GetPaymentDetailRequestHandler(IPaymentRepository repository)
    {
        _repository = repository;
    }

    public async Task<PaymentDTO> Handle(GetPaymentDetailRequest request, CancellationToken cancellationToken)
    {
        var payment = await _repository.GetByIdAsync(request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(SupplierPayment), request.Id);
        return payment.ToDTO();
    }
}
