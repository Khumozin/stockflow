using MediatR;
using StockFlow.Inventory.Application.Contracts.Infrastructure;
using StockFlow.Inventory.Application.DTOs.Validators;
using StockFlow.Inventory.Application.Features.Commands.Requests;
using StockFlow.Inventory.Application.Mappings;
using StockFlow.Inventory.Application.Responses;

namespace StockFlow.Inventory.Application.Features.Commands.Handlers;

public class CreateSupplierCommandHandler : IRequestHandler<CreateSupplierCommand, BaseCommandResponse>
{
    private readonly ISupplierRepository _supplierRepository;
    private readonly TimeProvider _timeProvider;

    public CreateSupplierCommandHandler(ISupplierRepository supplierRepository, TimeProvider timeProvider)
    {
        _supplierRepository = supplierRepository;
        _timeProvider = timeProvider;
    }

    public async Task<BaseCommandResponse> Handle(CreateSupplierCommand request, CancellationToken cancellationToken)
    {
        var response = new BaseCommandResponse();
        var validator = new CreateSupplierDTOValidator();
        var validationResult = await validator.ValidateAsync(request.CreateSupplierDto, cancellationToken);

        if (!validationResult.IsValid)
        {
            response.Success = false;
            response.Message = "Creation failed.";
            response.Errors = validationResult.Errors.Select(e => e.ErrorMessage).ToList();
            return response;
        }

        var supplier = request.CreateSupplierDto.ToEntity();
        var now = _timeProvider.GetUtcNow().UtcDateTime;
        supplier.Id = Guid.NewGuid();
        supplier.CreatedAt = now;
        supplier.UpdatedAt = now;

        await _supplierRepository.AddAsync(supplier, cancellationToken);

        response.Id = supplier.Id;
        response.Success = true;
        response.Message = "Creation successful.";
        return response;
    }
}
