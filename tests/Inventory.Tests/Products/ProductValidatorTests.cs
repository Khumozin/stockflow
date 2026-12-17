using FluentValidation.TestHelper;
using StockFlow.Inventory.Application.DTOs;
using StockFlow.Inventory.Application.DTOs.Validators;

namespace Inventory.Tests.Products;

public class ProductValidatorTests
{
    private readonly CreateProductDTOValidator _validator = new();

    private static CreateProductDTO Valid() => new()
    {
        Name = "Widget",
        Sku = "WID-001",
        UnitPrice = 10,
        Quantity = 0,
        ReorderLevel = 0,
        SupplierId = Guid.NewGuid(),
    };

    [Fact]
    public void Validate_ValidDto_HasNoErrors() => _validator.TestValidate(Valid()).ShouldNotHaveAnyValidationErrors();

    [Theory]
    [InlineData("")]
    [InlineData("has space")]
    [InlineData("bad/char")]
    public void Validate_InvalidSku_HasError(string sku)
    {
        var dto = Valid();
        dto.Sku = sku;

        _validator.TestValidate(dto).ShouldHaveValidationErrorFor(x => x.Sku);
    }

    [Fact]
    public void Validate_NegativeQuantity_ReportsMessage()
    {
        var dto = Valid();
        dto.Quantity = -1;

        _validator.TestValidate(dto).ShouldHaveValidationErrorFor(x => x.Quantity).WithErrorMessage("Quantity must not be negative.");
    }

    [Fact]
    public void Validate_EmptySupplier_ReportsRequired()
    {
        var dto = Valid();
        dto.SupplierId = Guid.Empty;

        _validator.TestValidate(dto).ShouldHaveValidationErrorFor(x => x.SupplierId);
    }

    [Fact]
    public void Validate_NegativeReorderLevel_HasError()
    {
        var dto = Valid();
        dto.ReorderLevel = -3;

        _validator.TestValidate(dto).ShouldHaveValidationErrorFor(x => x.ReorderLevel);
    }
}
