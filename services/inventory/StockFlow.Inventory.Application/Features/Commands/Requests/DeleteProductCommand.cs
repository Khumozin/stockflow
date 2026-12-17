using MediatR;

namespace StockFlow.Inventory.Application.Features.Commands.Requests;

public class DeleteProductCommand : IRequest<Unit>
{
    public Guid Id { get; set; }
}
