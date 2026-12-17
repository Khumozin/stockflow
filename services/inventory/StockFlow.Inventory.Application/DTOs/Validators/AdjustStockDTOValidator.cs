using FluentValidation;
using StockFlow.Inventory.Domain.Entities;

namespace StockFlow.Inventory.Application.DTOs.Validators;

public class AdjustStockDTOValidator : AbstractValidator<AdjustStockDTO>
{
    public AdjustStockDTOValidator()
    {
        RuleFor(p => p.ProductId).NotEmpty().WithMessage("{PropertyName} is required.");

        RuleFor(p => p.Type)
            .Must(type => Enum.TryParse<StockMovementType>(type, ignoreCase: false, out _))
            .WithMessage("Type must be Increase or Decrease.");

        RuleFor(p => p.Quantity)
            .GreaterThan(0).WithMessage("{PropertyName} must be greater than zero.")
            .LessThanOrEqualTo(1_000_000).WithMessage("{PropertyName} must not exceed 1000000.");

        RuleFor(p => p.Reason)
            .NotEmpty().WithMessage("{PropertyName} is required.")
            .MaximumLength(200).WithMessage("{PropertyName} must not exceed {MaxLength} characters.");
    }
}
