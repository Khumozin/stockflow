using MediatR;
using StockFlow.Payment.Application.DTOs;

namespace StockFlow.Payment.Application.Features.Commands.Requests;

public class InitiatePaymentCommand : IRequest<PaymentDTO>
{
    public InitiatePaymentDTO InitiatePaymentDto { get; set; } = new();
}
