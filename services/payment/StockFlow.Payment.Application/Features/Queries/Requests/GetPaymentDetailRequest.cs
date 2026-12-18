using MediatR;
using StockFlow.Payment.Application.DTOs;

namespace StockFlow.Payment.Application.Features.Queries.Requests;

public class GetPaymentDetailRequest : IRequest<PaymentDTO>
{
    public Guid Id { get; set; }
}
