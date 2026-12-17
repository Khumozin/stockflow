using MediatR;
using StockFlow.Inventory.Application.Contracts.Infrastructure;
using StockFlow.Inventory.Application.DTOs.Validators;
using StockFlow.Inventory.Application.Exceptions;
using StockFlow.Inventory.Application.Features.Commands.Requests;
using StockFlow.Inventory.Application.Mappings;
using StockFlow.Inventory.Domain.Entities;

namespace StockFlow.Inventory.Application.Features.Commands.Handlers;

public class UpdateProductCommandHandler : IRequestHandler<UpdateProductCommand, Unit>
{
    private readonly IProductRepository _productRepository;
    private readonly ISupplierRepository _supplierRepository;
    private readonly TimeProvider _timeProvider;

    public UpdateProductCommandHandler(
        IProductRepository productRepository,
        ISupplierRepository supplierRepository,
        TimeProvider timeProvider)
    {
        _productRepository = productRepository;
        _supplierRepository = supplierRepository;
        _timeProvider = timeProvider;
    }

    public async Task<Unit> Handle(UpdateProductCommand request, CancellationToken cancellationToken)
    {
        var dto = request.UpdateProductDto;
        var validationResult = await new UpdateProductDTOValidator().ValidateAsync(dto, cancellationToken);
        if (!validationResult.IsValid)
        {
            throw new ValidationException(validationResult);
        }

        var product = await _productRepository.GetByIdAsync(dto.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(Product), dto.Id);

        if (await _supplierRepository.GetByIdAsync(dto.SupplierId, cancellationToken) is null)
        {
            throw new BadRequestException("Supplier does not exist.");
        }

        dto.ApplyTo(product);
        product.UpdatedAt = _timeProvider.GetUtcNow().UtcDateTime;

        if (!await _productRepository.UpdateAsync(product, cancellationToken))
        {
            throw new NotFoundException(nameof(Product), product.Id);
        }

        return Unit.Value;
    }
}
