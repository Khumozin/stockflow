using MediatR;
using StockFlow.Payment.Application.Contracts.Infrastructure;
using StockFlow.Payment.Application.DTOs;
using StockFlow.Payment.Application.Features.Queries.Requests;
using StockFlow.Payment.Application.Mappings;

namespace StockFlow.Payment.Application.Features.Queries.Handlers;

public class GetPaymentListRequestHandler : IRequestHandler<GetPaymentListRequest, List<PaymentDTO>>
{
    private const int MaxLimit = 500;

    private readonly IPaymentRepository _repository;

    public GetPaymentListRequestHandler(IPaymentRepository repository)
    {
        _repository = repository;
    }

    public async Task<List<PaymentDTO>> Handle(GetPaymentListRequest request, CancellationToken cancellationToken)
    {
        var payments = await _repository.GetRecentAsync(Math.Clamp(request.Limit, 1, MaxLimit), cancellationToken);
        return payments.Select(p => p.ToDTO()).ToList();
    }
}
