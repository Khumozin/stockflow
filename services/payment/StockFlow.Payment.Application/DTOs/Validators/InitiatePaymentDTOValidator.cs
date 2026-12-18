using FluentValidation;

namespace StockFlow.Payment.Application.DTOs.Validators;

public class InitiatePaymentDTOValidator : AbstractValidator<InitiatePaymentDTO>
{
    /// <summary>The invoice reference is shown on the supplier's bank statement, where Stitch allows 20 characters.</summary>
    public const int MaxReferenceLength = 20;

    public InitiatePaymentDTOValidator()
    {
        RuleFor(p => p.SupplierId).NotEmpty().WithMessage("{PropertyName} is required.");

        RuleFor(p => p.SupplierName)
            .NotEmpty().WithMessage("{PropertyName} is required.")
            .MaximumLength(100).WithMessage("{PropertyName} must not exceed {MaxLength} characters.");

        RuleFor(p => p.InvoiceReference)
            .NotEmpty().WithMessage("Invoice reference is required.")
            .MaximumLength(MaxReferenceLength).WithMessage("Invoice reference must not exceed {MaxLength} characters.")
            .Matches("^[A-Za-z0-9._/-]*$").WithMessage("Invoice reference may only contain letters, numbers, dots, dashes, slashes and underscores.");

        RuleFor(p => p.Amount)
            .GreaterThan(0).WithMessage("Amount must be greater than zero.")
            .LessThanOrEqualTo(10_000_000m).WithMessage("Amount must not exceed 10000000.")
            .Must(a => decimal.Round(a, 2) == a).WithMessage("Amount must have at most two decimal places.");
    }
}
