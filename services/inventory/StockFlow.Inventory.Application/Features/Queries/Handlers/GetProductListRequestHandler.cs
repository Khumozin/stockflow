using MediatR;
using StockFlow.Inventory.Application.Contracts.Infrastructure;
using StockFlow.Inventory.Application.DTOs;
using StockFlow.Inventory.Application.Features.Queries.Requests;
using StockFlow.Inventory.Application.Mappings;

namespace StockFlow.Inventory.Application.Features.Queries.Handlers;

public class GetProductListRequestHandler : IRequestHandler<GetProductListRequest, List<ProductDTO>>
{
    private readonly IProductRepository _productRepository;

    public GetProductListRequestHandler(IProductRepository productRepository)
    {
        _productRepository = productRepository;
    }

    public async Task<List<ProductDTO>> Handle(GetProductListRequest request, CancellationToken cancellationToken)
    {
        var products = await _productRepository.GetAllAsync(cancellationToken);
        return products.OrderBy(p => p.Name, StringComparer.OrdinalIgnoreCase).Select(p => p.ToDTO()).ToList();
    }
}
