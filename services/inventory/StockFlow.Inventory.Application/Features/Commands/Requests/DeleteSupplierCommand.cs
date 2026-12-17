using MediatR;

namespace StockFlow.Inventory.Application.Features.Commands.Requests;

public class DeleteSupplierCommand : IRequest<Unit>
{
    public Guid Id { get; set; }
}
