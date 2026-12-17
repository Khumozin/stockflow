using MediatR;
using StockFlow.Inventory.Application.Contracts.Infrastructure;
using StockFlow.Inventory.Application.DTOs;
using StockFlow.Inventory.Application.Features.Queries.Requests;
using StockFlow.Inventory.Application.Mappings;

namespace StockFlow.Inventory.Application.Features.Queries.Handlers;

public class GetSupplierListRequestHandler : IRequestHandler<GetSupplierListRequest, List<SupplierDTO>>
{
    private readonly ISupplierRepository _supplierRepository;

    public GetSupplierListRequestHandler(ISupplierRepository supplierRepository)
    {
        _supplierRepository = supplierRepository;
    }

    public async Task<List<SupplierDTO>> Handle(GetSupplierListRequest request, CancellationToken cancellationToken)
    {
        var suppliers = await _supplierRepository.GetAllAsync(cancellationToken);
        return suppliers.OrderBy(s => s.Name, StringComparer.OrdinalIgnoreCase).Select(s => s.ToDTO()).ToList();
    }
}
