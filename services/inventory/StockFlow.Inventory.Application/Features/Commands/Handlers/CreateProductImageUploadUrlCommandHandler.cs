using MediatR;
using StockFlow.Inventory.Application.Contracts.Infrastructure;
using StockFlow.Inventory.Application.DTOs;
using StockFlow.Inventory.Application.DTOs.Validators;
using StockFlow.Inventory.Application.Exceptions;
using StockFlow.Inventory.Application.Features.Commands.Requests;
using StockFlow.Inventory.Domain.Entities;

namespace StockFlow.Inventory.Application.Features.Commands.Handlers;

public class CreateProductImageUploadUrlCommandHandler : IRequestHandler<CreateProductImageUploadUrlCommand, ImageUploadUrlDTO>
{
    private readonly IProductRepository _productRepository;
    private readonly IImageStorage _imageStorage;

    public CreateProductImageUploadUrlCommandHandler(IProductRepository productRepository, IImageStorage imageStorage)
    {
        _productRepository = productRepository;
        _imageStorage = imageStorage;
    }

    public async Task<ImageUploadUrlDTO> Handle(CreateProductImageUploadUrlCommand request, CancellationToken cancellationToken)
    {
        var validationResult = await new ImageUploadRequestDTOValidator().ValidateAsync(request.ImageUploadRequestDto, cancellationToken);
        if (!validationResult.IsValid)
        {
            throw new ValidationException(validationResult);
        }

        if (await _productRepository.GetByIdAsync(request.ProductId, cancellationToken) is null)
        {
            throw new NotFoundException(nameof(Product), request.ProductId);
        }

        var objectKey = ImageRules.NewObjectKey(request.ProductId, request.ImageUploadRequestDto.ContentType);
        var target = await _imageStorage.CreateUploadTargetAsync(
            objectKey,
            request.ImageUploadRequestDto.ContentType,
            ImageRules.UploadUrlLifetime,
            cancellationToken);

        return new ImageUploadUrlDTO { UploadUrl = target.UploadUrl, ObjectKey = objectKey, ExpiresAt = target.ExpiresAt };
    }
}
