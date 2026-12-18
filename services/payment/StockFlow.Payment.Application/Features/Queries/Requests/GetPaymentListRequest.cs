using MediatR;
using StockFlow.Payment.Application.DTOs;

namespace StockFlow.Payment.Application.Features.Queries.Requests;

public class GetPaymentListRequest : IRequest<List<PaymentDTO>>
{
    public int Limit { get; set; } = 200;
}
