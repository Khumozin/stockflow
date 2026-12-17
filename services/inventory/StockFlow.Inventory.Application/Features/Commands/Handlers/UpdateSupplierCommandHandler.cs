using MediatR;
using StockFlow.Inventory.Application.Contracts.Infrastructure;
using StockFlow.Inventory.Application.DTOs.Validators;
using StockFlow.Inventory.Application.Exceptions;
using StockFlow.Inventory.Application.Features.Commands.Requests;
using StockFlow.Inventory.Application.Mappings;
using StockFlow.Inventory.Domain.Entities;

namespace StockFlow.Inventory.Application.Features.Commands.Handlers;

public class UpdateSupplierCommandHandler : IRequestHandler<UpdateSupplierCommand, Unit>
{
    private readonly ISupplierRepository _supplierRepository;
    private readonly TimeProvider _timeProvider;

    public UpdateSupplierCommandHandler(ISupplierRepository supplierRepository, TimeProvider timeProvider)
    {
        _supplierRepository = supplierRepository;
        _timeProvider = timeProvider;
    }

    public async Task<Unit> Handle(UpdateSupplierCommand request, CancellationToken cancellationToken)
    {
        var validator = new UpdateSupplierDTOValidator();
        var validationResult = await validator.ValidateAsync(request.UpdateSupplierDto, cancellationToken);
        if (!validationResult.IsValid)
        {
            throw new ValidationException(validationResult);
        }

        var supplier = await _supplierRepository.GetByIdAsync(request.UpdateSupplierDto.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(Supplier), request.UpdateSupplierDto.Id);

        request.UpdateSupplierDto.ApplyTo(supplier);
        supplier.UpdatedAt = _timeProvider.GetUtcNow().UtcDateTime;

        if (!await _supplierRepository.UpdateAsync(supplier, cancellationToken))
        {
            throw new NotFoundException(nameof(Supplier), supplier.Id);
        }

        return Unit.Value;
    }
}
