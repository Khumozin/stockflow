using MediatR;
using StockFlow.Inventory.Application.Contracts.Infrastructure;
using StockFlow.Inventory.Application.Exceptions;
using StockFlow.Inventory.Application.Features.Commands.Requests;
using StockFlow.Inventory.Domain.Entities;

namespace StockFlow.Inventory.Application.Features.Commands.Handlers;

public class DeleteSupplierCommandHandler : IRequestHandler<DeleteSupplierCommand, Unit>
{
    private readonly ISupplierRepository _supplierRepository;

    public DeleteSupplierCommandHandler(ISupplierRepository supplierRepository)
    {
        _supplierRepository = supplierRepository;
    }

    public async Task<Unit> Handle(DeleteSupplierCommand request, CancellationToken cancellationToken)
    {
        if (!await _supplierRepository.DeleteAsync(request.Id, cancellationToken))
        {
            throw new NotFoundException(nameof(Supplier), request.Id);
        }

        return Unit.Value;
    }
}
