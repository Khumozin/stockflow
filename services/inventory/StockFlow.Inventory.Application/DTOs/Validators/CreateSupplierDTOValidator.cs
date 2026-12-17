using FluentValidation;

namespace StockFlow.Inventory.Application.DTOs.Validators;

public class CreateSupplierDTOValidator : AbstractValidator<CreateSupplierDTO>
{
    public CreateSupplierDTOValidator()
    {
        Include(new ISupplierDTOValidator());
    }
}
