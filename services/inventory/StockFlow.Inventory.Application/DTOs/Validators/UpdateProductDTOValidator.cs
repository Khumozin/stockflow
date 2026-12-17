using FluentValidation;

namespace StockFlow.Inventory.Application.DTOs.Validators;

public class UpdateProductDTOValidator : AbstractValidator<UpdateProductDTO>
{
    public UpdateProductDTOValidator()
    {
        Include(new IProductDTOValidator());

        RuleFor(p => p.Id).NotEmpty().WithMessage("{PropertyName} is required.");
    }
}
