using FluentValidation.TestHelper;
using StockFlow.Inventory.Application.DTOs;
using StockFlow.Inventory.Application.DTOs.Validators;

namespace Inventory.Tests.Suppliers;

public class SupplierValidatorTests
{
    private readonly CreateSupplierDTOValidator _validator = new();

    private static CreateSupplierDTO Valid() => new()
    {
        Name = "Acme",
        ContactName = "Jane",
        Email = "jane@acme.co.za",
        Phone = "123",
    };

    [Fact]
    public void Validate_ValidDto_HasNoErrors()
    {
        _validator.TestValidate(Valid()).ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Validate_EmptyName_ReportsRequiredMessage()
    {
        var dto = Valid();
        dto.Name = "";

        _validator.TestValidate(dto).ShouldHaveValidationErrorFor(x => x.Name).WithErrorMessage("Name is required.");
    }

    [Fact]
    public void Validate_NameOver100Characters_ReportsMaxLengthMessage()
    {
        var dto = Valid();
        dto.Name = new string('a', 101);

        _validator.TestValidate(dto).ShouldHaveValidationErrorFor(x => x.Name)
            .WithErrorMessage("Name must not exceed 100 characters.");
    }

    [Fact]
    public void Validate_BadEmail_ReportsEmailMessage()
    {
        var dto = Valid();
        dto.Email = "nope";

        _validator.TestValidate(dto).ShouldHaveValidationErrorFor(x => x.Email);
    }
}
