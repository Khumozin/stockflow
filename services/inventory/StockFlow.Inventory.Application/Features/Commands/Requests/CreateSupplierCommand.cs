using MediatR;
using StockFlow.Inventory.Application.DTOs;
using StockFlow.Inventory.Application.Responses;

namespace StockFlow.Inventory.Application.Features.Commands.Requests;

public class CreateSupplierCommand : IRequest<BaseCommandResponse>
{
    public CreateSupplierDTO CreateSupplierDto { get; set; } = new();
}
