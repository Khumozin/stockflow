using FluentValidation;

namespace StockFlow.Inventory.Application.DTOs.Validators;

public class ConfirmProductImageDTOValidator : AbstractValidator<ConfirmProductImageDTO>
{
    public ConfirmProductImageDTOValidator()
    {
        RuleFor(p => p.ObjectKey)
            .NotEmpty().WithMessage("Object Key is required.")
            .MaximumLength(300).WithMessage("{PropertyName} must not exceed {MaxLength} characters.");
    }
}
