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
    private readonly IImageStorage _imageStorage;

    public GetProductDetailRequestHandler(IProductRepository productRepository, IImageStorage imageStorage)
    {
        _productRepository = productRepository;
        _imageStorage = imageStorage;
    }

    public async Task<ProductDTO> Handle(GetProductDetailRequest request, CancellationToken cancellationToken)
    {
        var product = await _productRepository.GetByIdAsync(request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(Product), request.Id);
        var imageUrl = string.IsNullOrEmpty(product.ImageKey)
            ? null
            : _imageStorage.CreateDownloadUrl(product.ImageKey, ImageRules.DownloadUrlLifetime);
        return product.ToDTO(imageUrl);
    }
}
