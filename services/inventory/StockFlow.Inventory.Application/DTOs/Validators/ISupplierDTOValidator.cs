using FluentValidation;

namespace StockFlow.Inventory.Application.DTOs.Validators;

public class ISupplierDTOValidator : AbstractValidator<ISupplierDTO>
{
    public ISupplierDTOValidator()
    {
        RuleFor(p => p.Name)
            .NotEmpty().WithMessage("{PropertyName} is required.")
            .MaximumLength(100).WithMessage("{PropertyName} must not exceed {MaxLength} characters.");

        RuleFor(p => p.ContactName)
            .NotEmpty().WithMessage("{PropertyName} is required.")
            .MaximumLength(100).WithMessage("{PropertyName} must not exceed {MaxLength} characters.");

        RuleFor(p => p.Email)
            .NotEmpty().WithMessage("{PropertyName} is required.")
            .EmailAddress().WithMessage("{PropertyName} must be a valid email address.")
            .MaximumLength(254).WithMessage("{PropertyName} must not exceed {MaxLength} characters.");

        RuleFor(p => p.Phone)
            .NotEmpty().WithMessage("{PropertyName} is required.")
            .MaximumLength(30).WithMessage("{PropertyName} must not exceed {MaxLength} characters.");

        RuleFor(p => p.Address)
            .MaximumLength(300).WithMessage("{PropertyName} must not exceed {MaxLength} characters.");
    }
}
