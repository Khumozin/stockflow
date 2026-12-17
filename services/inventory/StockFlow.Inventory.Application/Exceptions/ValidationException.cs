using FluentValidation.Results;

namespace StockFlow.Inventory.Application.Exceptions;

public class ValidationException : ApplicationException
{
    public List<string> Errors { get; } = new();

    public ValidationException(ValidationResult validationResult)
        : base("Validation failed.")
    {
        foreach (var error in validationResult.Errors)
        {
            Errors.Add(error.ErrorMessage);
        }
    }
}
