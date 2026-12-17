using MediatR;
using StockFlow.Inventory.Application.Contracts.Infrastructure;
using StockFlow.Inventory.Application.DTOs;
using StockFlow.Inventory.Application.Exceptions;
using StockFlow.Inventory.Application.Features.Queries.Requests;
using StockFlow.Inventory.Application.Mappings;
using StockFlow.Inventory.Domain.Entities;

namespace StockFlow.Inventory.Application.Features.Queries.Handlers;

public class GetSupplierDetailRequestHandler : IRequestHandler<GetSupplierDetailRequest, SupplierDTO>
{
    private readonly ISupplierRepository _supplierRepository;

    public GetSupplierDetailRequestHandler(ISupplierRepository supplierRepository)
    {
        _supplierRepository = supplierRepository;
    }

    public async Task<SupplierDTO> Handle(GetSupplierDetailRequest request, CancellationToken cancellationToken)
    {
        var supplier = await _supplierRepository.GetByIdAsync(request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(Supplier), request.Id);
        return supplier.ToDTO();
    }
}
