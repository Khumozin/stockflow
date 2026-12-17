using MediatR;
using StockFlow.Inventory.Application.Contracts.Infrastructure;
using StockFlow.Inventory.Application.Exceptions;
using StockFlow.Inventory.Application.Features.Commands.Requests;
using StockFlow.Inventory.Domain.Entities;

namespace StockFlow.Inventory.Application.Features.Commands.Handlers;

public class DeleteSupplierCommandHandler : IRequestHandler<DeleteSupplierCommand, Unit>
{
    private readonly ISupplierRepository _supplierRepository;
    private readonly IProductRepository _productRepository;

    public DeleteSupplierCommandHandler(ISupplierRepository supplierRepository, IProductRepository productRepository)
    {
        _supplierRepository = supplierRepository;
        _productRepository = productRepository;
    }

    public async Task<Unit> Handle(DeleteSupplierCommand request, CancellationToken cancellationToken)
    {
        if (await _productRepository.AnyForSupplierAsync(request.Id, cancellationToken))
        {
            throw new ConflictException("This supplier still has products. Reassign or delete them first.");
        }

        if (!await _supplierRepository.DeleteAsync(request.Id, cancellationToken))
        {
            throw new NotFoundException(nameof(Supplier), request.Id);
        }

        return Unit.Value;
    }
}
