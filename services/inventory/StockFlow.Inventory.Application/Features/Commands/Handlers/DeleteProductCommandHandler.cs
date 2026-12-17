using MediatR;
using Microsoft.Extensions.Logging;
using StockFlow.Inventory.Application.Contracts.Infrastructure;
using StockFlow.Inventory.Application.Exceptions;
using StockFlow.Inventory.Application.Features.Commands.Requests;
using StockFlow.Inventory.Domain.Entities;

namespace StockFlow.Inventory.Application.Features.Commands.Handlers;

public class DeleteProductCommandHandler : IRequestHandler<DeleteProductCommand, Unit>
{
    private readonly IProductRepository _productRepository;
    private readonly IImageStorage _imageStorage;
    private readonly ILogger<DeleteProductCommandHandler> _logger;

    public DeleteProductCommandHandler(
        IProductRepository productRepository,
        IImageStorage imageStorage,
        ILogger<DeleteProductCommandHandler> logger)
    {
        _productRepository = productRepository;
        _imageStorage = imageStorage;
        _logger = logger;
    }

    public async Task<Unit> Handle(DeleteProductCommand request, CancellationToken cancellationToken)
    {
        var product = await _productRepository.GetByIdAsync(request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(Product), request.Id);

        if (!await _productRepository.DeleteAsync(product, cancellationToken))
        {
            throw new NotFoundException(nameof(Product), request.Id);
        }

        if (!string.IsNullOrEmpty(product.ImageKey))
        {
            try
            {
                await _imageStorage.DeleteAsync(product.ImageKey, cancellationToken);
            }
            catch (Exception ex)
            {
                // The product is already gone; do not turn that into an error for the caller.
                _logger.LogWarning(ex, "Could not delete image {ObjectKey} of deleted product {ProductId}", product.ImageKey, product.Id);
            }
        }

        return Unit.Value;
    }
}
