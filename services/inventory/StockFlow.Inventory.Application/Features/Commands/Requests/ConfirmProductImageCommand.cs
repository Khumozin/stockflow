using MediatR;
using StockFlow.Inventory.Application.DTOs;

namespace StockFlow.Inventory.Application.Features.Commands.Requests;

public class ConfirmProductImageCommand : IRequest<Unit>
{
    public Guid ProductId { get; set; }
    public ConfirmProductImageDTO ConfirmProductImageDto { get; set; } = new();
}
