using FluentValidation;

namespace StockFlow.Inventory.Application.DTOs.Validators;

public class IProductDTOValidator : AbstractValidator<IProductDTO>
{
    public IProductDTOValidator()
    {
        RuleFor(p => p.Name)
            .NotEmpty().WithMessage("{PropertyName} is required.")
            .MaximumLength(100).WithMessage("{PropertyName} must not exceed {MaxLength} characters.");

        RuleFor(p => p.Description)
            .MaximumLength(500).WithMessage("{PropertyName} must not exceed {MaxLength} characters.");

        RuleFor(p => p.UnitPrice)
            .GreaterThanOrEqualTo(0).WithMessage("{PropertyName} must not be negative.")
            .LessThanOrEqualTo(10_000_000).WithMessage("{PropertyName} must not exceed 10000000.");

        RuleFor(p => p.ReorderLevel)
            .GreaterThanOrEqualTo(0).WithMessage("{PropertyName} must not be negative.");

        RuleFor(p => p.SupplierId)
            .NotEmpty().WithMessage("{PropertyName} is required.");
    }
}
