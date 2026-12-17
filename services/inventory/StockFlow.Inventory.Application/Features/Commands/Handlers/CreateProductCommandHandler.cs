using MediatR;
using StockFlow.Inventory.Application.Contracts.Identity;
using StockFlow.Inventory.Application.Contracts.Infrastructure;
using StockFlow.Inventory.Application.DTOs.Validators;
using StockFlow.Inventory.Application.Features.Commands.Requests;
using StockFlow.Inventory.Application.Mappings;
using StockFlow.Inventory.Application.Responses;
using StockFlow.Inventory.Domain.Entities;

namespace StockFlow.Inventory.Application.Features.Commands.Handlers;

public class CreateProductCommandHandler : IRequestHandler<CreateProductCommand, BaseCommandResponse>
{
    private readonly IProductRepository _productRepository;
    private readonly ISupplierRepository _supplierRepository;
    private readonly ICurrentUser _currentUser;
    private readonly TimeProvider _timeProvider;

    public CreateProductCommandHandler(
        IProductRepository productRepository,
        ISupplierRepository supplierRepository,
        ICurrentUser currentUser,
        TimeProvider timeProvider)
    {
        _productRepository = productRepository;
        _supplierRepository = supplierRepository;
        _currentUser = currentUser;
        _timeProvider = timeProvider;
    }

    public async Task<BaseCommandResponse> Handle(CreateProductCommand request, CancellationToken cancellationToken)
    {
        var response = new BaseCommandResponse();
        var validator = new CreateProductDTOValidator();
        var validationResult = await validator.ValidateAsync(request.CreateProductDto, cancellationToken);
        var errors = validationResult.Errors.Select(e => e.ErrorMessage).ToList();

        if (validationResult.IsValid
            && await _supplierRepository.GetByIdAsync(request.CreateProductDto.SupplierId, cancellationToken) is null)
        {
            errors.Add("Supplier does not exist.");
        }

        if (errors.Count > 0)
        {
            response.Success = false;
            response.Message = "Creation failed.";
            response.Errors = errors;
            return response;
        }

        var product = request.CreateProductDto.ToEntity();
        var now = _timeProvider.GetUtcNow().UtcDateTime;
        product.Id = Guid.NewGuid();
        product.CreatedAt = now;
        product.UpdatedAt = now;

        StockMovement? initialMovement = product.Quantity > 0
            ? new StockMovement
            {
                Id = Guid.NewGuid(),
                ProductId = product.Id,
                Type = StockMovementType.Increase,
                Quantity = product.Quantity,
                QuantityAfter = product.Quantity,
                Reason = "Initial stock",
                CreatedBy = _currentUser.UserId,
                CreatedByName = _currentUser.UserName,
                CreatedAt = now,
                UpdatedAt = now,
            }
            : null;

        // Throws ConflictException (409) when the SKU is already taken.
        await _productRepository.AddAsync(product, initialMovement, cancellationToken);

        response.Id = product.Id;
        response.Success = true;
        response.Message = "Creation successful.";
        return response;
    }
}
