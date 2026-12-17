using MediatR;
using StockFlow.Inventory.Application.DTOs;

namespace StockFlow.Inventory.Application.Features.Commands.Requests;

public class UpdateSupplierCommand : IRequest<Unit>
{
    public UpdateSupplierDTO UpdateSupplierDto { get; set; } = new();
}
