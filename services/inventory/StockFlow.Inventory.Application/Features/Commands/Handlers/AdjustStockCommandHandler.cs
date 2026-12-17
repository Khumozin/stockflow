using MediatR;
using StockFlow.Inventory.Application.Contracts.Identity;
using StockFlow.Inventory.Application.Contracts.Infrastructure;
using StockFlow.Inventory.Application.DTOs;
using StockFlow.Inventory.Application.DTOs.Validators;
using StockFlow.Inventory.Application.Exceptions;
using StockFlow.Inventory.Application.Features.Commands.Requests;
using StockFlow.Inventory.Application.Mappings;
using StockFlow.Inventory.Domain.Entities;

namespace StockFlow.Inventory.Application.Features.Commands.Handlers;

public class AdjustStockCommandHandler : IRequestHandler<AdjustStockCommand, StockMovementDTO>
{
    /// <summary>How many times to re-read and retry when another adjustment lands first.</summary>
    internal const int MaxAttempts = 3;

    private readonly IProductRepository _productRepository;
    private readonly ICurrentUser _currentUser;
    private readonly TimeProvider _timeProvider;

    public AdjustStockCommandHandler(IProductRepository productRepository, ICurrentUser currentUser, TimeProvider timeProvider)
    {
        _productRepository = productRepository;
        _currentUser = currentUser;
        _timeProvider = timeProvider;
    }

    public async Task<StockMovementDTO> Handle(AdjustStockCommand request, CancellationToken cancellationToken)
    {
        var dto = request.AdjustStockDto;
        var validationResult = await new AdjustStockDTOValidator().ValidateAsync(dto, cancellationToken);
        if (!validationResult.IsValid)
        {
            throw new ValidationException(validationResult);
        }

        var type = Enum.Parse<StockMovementType>(dto.Type);

        // Staff may record stock going out (sales, damage, usage). Adding stock is an Admin decision.
        if (type == StockMovementType.Increase && !_currentUser.IsAdmin)
        {
            throw new ForbiddenException("Only an Admin can increase stock.");
        }

        for (var attempt = 1; ; attempt++)
        {
            var product = await _productRepository.GetByIdAsync(dto.ProductId, cancellationToken)
                ?? throw new NotFoundException(nameof(Product), dto.ProductId);

            var newQuantity = type == StockMovementType.Increase ? product.Quantity + dto.Quantity : product.Quantity - dto.Quantity;
            if (newQuantity < 0)
            {
                throw new BadRequestException($"Cannot remove {dto.Quantity} units: only {product.Quantity} in stock.");
            }

            var now = _timeProvider.GetUtcNow().UtcDateTime;
            var movement = new StockMovement
            {
                Id = Guid.NewGuid(),
                ProductId = product.Id,
                Type = type,
                Quantity = dto.Quantity,
                QuantityAfter = newQuantity,
                Reason = dto.Reason.Trim(),
                CreatedBy = _currentUser.UserId,
                CreatedByName = _currentUser.UserName,
                CreatedAt = now,
                UpdatedAt = now,
            };

            try
            {
                await _productRepository.AdjustStockAsync(product.Id, product.Quantity, newQuantity, now, movement, cancellationToken);
                return movement.ToDTO();
            }
            catch (ConflictException) when (attempt < MaxAttempts)
            {
                // Someone else changed the quantity between our read and write. Re-read and re-check the rules.
            }
            catch (ConflictException)
            {
                throw new ConflictException("The stock level kept changing while saving. Please refresh and try again.");
            }
        }
    }
}
