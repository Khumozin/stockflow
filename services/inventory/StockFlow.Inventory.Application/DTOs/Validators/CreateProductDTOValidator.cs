using FluentValidation;

namespace StockFlow.Inventory.Application.DTOs.Validators;

public class CreateProductDTOValidator : AbstractValidator<CreateProductDTO>
{
    public CreateProductDTOValidator()
    {
        Include(new IProductDTOValidator());

        RuleFor(p => p.Sku)
            .NotEmpty().WithMessage("{PropertyName} is required.")
            .MaximumLength(40).WithMessage("{PropertyName} must not exceed {MaxLength} characters.")
            .Matches("^[A-Za-z0-9._-]+$").WithMessage("{PropertyName} may only contain letters, numbers, dots, dashes and underscores.");

        RuleFor(p => p.Quantity)
            .GreaterThanOrEqualTo(0).WithMessage("{PropertyName} must not be negative.");
    }
}
