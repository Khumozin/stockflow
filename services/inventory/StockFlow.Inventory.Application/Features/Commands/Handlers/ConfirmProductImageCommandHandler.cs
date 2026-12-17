using MediatR;
using Microsoft.Extensions.Logging;
using StockFlow.Inventory.Application.Contracts.Infrastructure;
using StockFlow.Inventory.Application.DTOs.Validators;
using StockFlow.Inventory.Application.Exceptions;
using StockFlow.Inventory.Application.Features.Commands.Requests;
using StockFlow.Inventory.Domain.Entities;

namespace StockFlow.Inventory.Application.Features.Commands.Handlers;

public class ConfirmProductImageCommandHandler : IRequestHandler<ConfirmProductImageCommand, Unit>
{
    private readonly IProductRepository _productRepository;
    private readonly IImageStorage _imageStorage;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<ConfirmProductImageCommandHandler> _logger;

    public ConfirmProductImageCommandHandler(
        IProductRepository productRepository,
        IImageStorage imageStorage,
        TimeProvider timeProvider,
        ILogger<ConfirmProductImageCommandHandler> logger)
    {
        _productRepository = productRepository;
        _imageStorage = imageStorage;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public async Task<Unit> Handle(ConfirmProductImageCommand request, CancellationToken cancellationToken)
    {
        var objectKey = request.ConfirmProductImageDto.ObjectKey;
        var validationResult = await new ConfirmProductImageDTOValidator().ValidateAsync(request.ConfirmProductImageDto, cancellationToken);
        if (!validationResult.IsValid)
        {
            throw new ValidationException(validationResult);
        }

        if (await _productRepository.GetByIdAsync(request.ProductId, cancellationToken) is null)
        {
            throw new NotFoundException(nameof(Product), request.ProductId);
        }

        // The key must be one this product was issued, so a caller cannot attach another product's image.
        if (!objectKey.StartsWith(ImageRules.KeyPrefix(request.ProductId), StringComparison.Ordinal))
        {
            throw new BadRequestException("Object Key does not belong to this product.");
        }

        var info = await _imageStorage.GetInfoAsync(objectKey, cancellationToken)
            ?? throw new BadRequestException("The uploaded image was not found. Upload it before confirming.");

        if (info.SizeBytes > ImageRules.MaxSizeBytes || !ImageRules.AllowedContentTypes.ContainsKey(info.ContentType))
        {
            // The presigned URL cannot cap size, so oversized or mistyped uploads are removed here.
            await _imageStorage.DeleteAsync(objectKey, cancellationToken);
            throw new BadRequestException("The uploaded image must be a JPEG, PNG or WebP of at most 2 MB.");
        }

        var change = await _productRepository.SetImageKeyAsync(request.ProductId, objectKey, _timeProvider.GetUtcNow().UtcDateTime, cancellationToken)
            ?? throw new NotFoundException(nameof(Product), request.ProductId);

        if (change.PreviousKey is not null && change.PreviousKey != objectKey)
        {
            await DeleteQuietlyAsync(change.PreviousKey, cancellationToken);
        }

        return Unit.Value;
    }

    private async Task DeleteQuietlyAsync(string objectKey, CancellationToken cancellationToken)
    {
        try
        {
            await _imageStorage.DeleteAsync(objectKey, cancellationToken);
        }
        catch (Exception ex)
        {
            // The new image is already saved; an orphaned old object is not worth failing the request.
            _logger.LogWarning(ex, "Could not delete previous image {ObjectKey}", objectKey);
        }
    }
}
