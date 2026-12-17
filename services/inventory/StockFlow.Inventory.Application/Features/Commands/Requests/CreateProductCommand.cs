using MediatR;
using StockFlow.Inventory.Application.DTOs;
using StockFlow.Inventory.Application.Responses;

namespace StockFlow.Inventory.Application.Features.Commands.Requests;

public class CreateProductCommand : IRequest<BaseCommandResponse>
{
    public CreateProductDTO CreateProductDto { get; set; } = new();
}
