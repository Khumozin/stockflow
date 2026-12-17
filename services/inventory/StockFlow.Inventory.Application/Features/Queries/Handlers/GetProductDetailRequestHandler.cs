using MediatR;
using StockFlow.Inventory.Application.Contracts.Infrastructure;
using StockFlow.Inventory.Application.DTOs;
using StockFlow.Inventory.Application.Exceptions;
using StockFlow.Inventory.Application.Features.Queries.Requests;
using StockFlow.Inventory.Application.Mappings;
using StockFlow.Inventory.Domain.Entities;

namespace StockFlow.Inventory.Application.Features.Queries.Handlers;

public class GetProductDetailRequestHandler : IRequestHandler<GetProductDetailRequest, ProductDTO>
{
    private readonly IProductRepository _productRepository;

    public GetProductDetailRequestHandler(IProductRepository productRepository)
    {
        _productRepository = productRepository;
    }

    public async Task<ProductDTO> Handle(GetProductDetailRequest request, CancellationToken cancellationToken)
    {
        var product = await _productRepository.GetByIdAsync(request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(Product), request.Id);
        return product.ToDTO();
    }
}
