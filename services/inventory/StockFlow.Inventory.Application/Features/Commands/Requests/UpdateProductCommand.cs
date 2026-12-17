using MediatR;
using StockFlow.Inventory.Application.DTOs;

namespace StockFlow.Inventory.Application.Features.Commands.Requests;

public class UpdateProductCommand : IRequest<Unit>
{
    public UpdateProductDTO UpdateProductDto { get; set; } = new();
}
