using MediatR;
using StockFlow.Payment.Application.DTOs;

namespace StockFlow.Payment.Application.Features.Commands.Requests;

public class RefreshPaymentStatusCommand : IRequest<PaymentDTO>
{
    public Guid PaymentId { get; set; }
}
