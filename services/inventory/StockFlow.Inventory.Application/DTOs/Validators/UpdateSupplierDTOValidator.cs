using FluentValidation;

namespace StockFlow.Inventory.Application.DTOs.Validators;

public class UpdateSupplierDTOValidator : AbstractValidator<UpdateSupplierDTO>
{
    public UpdateSupplierDTOValidator()
    {
        Include(new ISupplierDTOValidator());

        RuleFor(p => p.Id).NotEmpty().WithMessage("{PropertyName} is required.");
    }
}
