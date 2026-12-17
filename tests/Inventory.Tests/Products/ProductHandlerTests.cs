using Inventory.Tests.Support;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using StockFlow.Inventory.Application.Contracts.Identity;
using StockFlow.Inventory.Application.Contracts.Infrastructure;
using StockFlow.Inventory.Application.DTOs;
using StockFlow.Inventory.Application.Exceptions;
using StockFlow.Inventory.Application.Features.Commands.Handlers;
using StockFlow.Inventory.Application.Features.Commands.Requests;
using StockFlow.Inventory.Domain.Entities;

namespace Inventory.Tests.Products;

public class ProductHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 17, 10, 0, 0, TimeSpan.Zero);
    private static readonly Guid SupplierId = Guid.NewGuid();

    private readonly IProductRepository _products = Substitute.For<IProductRepository>();
    private readonly ISupplierRepository _suppliers = Substitute.For<ISupplierRepository>();
    private readonly IImageStorage _images = Substitute.For<IImageStorage>();
    private readonly ICurrentUser _user = Substitute.For<ICurrentUser>();
    private readonly TimeProvider _time = new FixedTimeProvider(Now);

    public ProductHandlerTests()
    {
        _user.UserId.Returns("user-42");
        _suppliers.GetByIdAsync(SupplierId, Arg.Any<CancellationToken>()).Returns(new Supplier { Id = SupplierId });
    }

    private CreateProductCommandHandler CreateHandler() => new(_products, _suppliers, _user, _time);

    private static CreateProductDTO ValidCreate(int quantity = 10) => new()
    {
        Name = " Widget ",
        Sku = "wid-001",
        Description = "A widget",
        UnitPrice = 19.99m,
        Quantity = quantity,
        ReorderLevel = 5,
        SupplierId = SupplierId,
    };

    [Fact]
    public async Task CreateProduct_ValidDtoWithStock_SavesProductWithUppercaseSkuAndInitialMovement()
    {
        var response = await CreateHandler().Handle(new CreateProductCommand { CreateProductDto = ValidCreate(10) }, default);

        Assert.True(response.Success);
        await _products.Received(1).AddAsync(
            Arg.Is<Product>(p => p.Id == response.Id && p.Name == "Widget" && p.Sku == "WID-001" && p.Quantity == 10),
            Arg.Is<StockMovement?>(m => m != null
                && m.ProductId == response.Id
                && m.Type == StockMovementType.Increase
                && m.Quantity == 10
                && m.QuantityAfter == 10
                && m.Reason == "Initial stock"
                && m.CreatedBy == "user-42"),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CreateProduct_ZeroQuantity_SavesProductWithoutInitialMovement()
    {
        await CreateHandler().Handle(new CreateProductCommand { CreateProductDto = ValidCreate(0) }, default);

        await _products.Received(1).AddAsync(Arg.Any<Product>(), null, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CreateProduct_UnknownSupplier_ReturnsFailedResponseAndDoesNotSave()
    {
        _suppliers.GetByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns((Supplier?)null);

        var response = await CreateHandler().Handle(new CreateProductCommand { CreateProductDto = ValidCreate() }, default);

        Assert.False(response.Success);
        Assert.Contains("Supplier does not exist.", response.Errors);
        await _products.DidNotReceive().AddAsync(Arg.Any<Product>(), Arg.Any<StockMovement?>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CreateProduct_InvalidDto_ReturnsAllValidationErrors()
    {
        var dto = ValidCreate();
        dto.Name = "";
        dto.UnitPrice = -1;

        var response = await CreateHandler().Handle(new CreateProductCommand { CreateProductDto = dto }, default);

        Assert.False(response.Success);
        Assert.Contains("Name is required.", response.Errors);
        Assert.Contains("Unit Price must not be negative.", response.Errors);
    }

    [Fact]
    public async Task CreateProduct_DuplicateSku_PropagatesConflict()
    {
        _products.AddAsync(Arg.Any<Product>(), Arg.Any<StockMovement?>(), Arg.Any<CancellationToken>())
            .Returns<Task>(_ => throw new ConflictException("A product with SKU 'WID-001' already exists."));

        await Assert.ThrowsAsync<ConflictException>(() =>
            CreateHandler().Handle(new CreateProductCommand { CreateProductDto = ValidCreate() }, default));
    }

    [Fact]
    public async Task UpdateProduct_ExistingProduct_ChangesEditableFieldsButNotSkuOrQuantity()
    {
        var existing = new Product { Id = Guid.NewGuid(), Name = "Old", Sku = "OLD-1", Quantity = 7, SupplierId = SupplierId };
        _products.GetByIdAsync(existing.Id, Arg.Any<CancellationToken>()).Returns(existing);
        _products.UpdateAsync(Arg.Any<Product>(), Arg.Any<CancellationToken>()).Returns(true);
        var handler = new UpdateProductCommandHandler(_products, _suppliers, _time);

        await handler.Handle(new UpdateProductCommand
        {
            UpdateProductDto = new UpdateProductDTO { Id = existing.Id, Name = "New", UnitPrice = 5, ReorderLevel = 2, SupplierId = SupplierId },
        }, default);

        await _products.Received(1).UpdateAsync(
            Arg.Is<Product>(p => p.Name == "New" && p.Sku == "OLD-1" && p.Quantity == 7 && p.UpdatedAt == Now.UtcDateTime),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task UpdateProduct_MissingProduct_ThrowsNotFound()
    {
        _products.GetByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns((Product?)null);
        var handler = new UpdateProductCommandHandler(_products, _suppliers, _time);

        await Assert.ThrowsAsync<NotFoundException>(() => handler.Handle(new UpdateProductCommand
        {
            UpdateProductDto = new UpdateProductDTO { Id = Guid.NewGuid(), Name = "n", SupplierId = SupplierId },
        }, default));
    }

    [Fact]
    public async Task UpdateProduct_UnknownSupplier_ThrowsBadRequest()
    {
        var existing = new Product { Id = Guid.NewGuid(), Name = "Old" };
        _products.GetByIdAsync(existing.Id, Arg.Any<CancellationToken>()).Returns(existing);
        _suppliers.GetByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns((Supplier?)null);
        var handler = new UpdateProductCommandHandler(_products, _suppliers, _time);

        await Assert.ThrowsAsync<BadRequestException>(() => handler.Handle(new UpdateProductCommand
        {
            UpdateProductDto = new UpdateProductDTO { Id = existing.Id, Name = "n", SupplierId = Guid.NewGuid() },
        }, default));
    }

    [Fact]
    public async Task DeleteProduct_MissingProduct_ThrowsNotFound()
    {
        _products.GetByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns((Product?)null);
        var handler = new DeleteProductCommandHandler(_products, _images, NullLogger<DeleteProductCommandHandler>.Instance);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(new DeleteProductCommand { Id = Guid.NewGuid() }, default));
    }

    [Fact]
    public async Task DeleteProduct_ExistingProduct_DeletesIt()
    {
        var existing = new Product { Id = Guid.NewGuid(), Sku = "X" };
        _products.GetByIdAsync(existing.Id, Arg.Any<CancellationToken>()).Returns(existing);
        _products.DeleteAsync(existing, Arg.Any<CancellationToken>()).Returns(true);
        var handler = new DeleteProductCommandHandler(_products, _images, NullLogger<DeleteProductCommandHandler>.Instance);

        await handler.Handle(new DeleteProductCommand { Id = existing.Id }, default);

        await _products.Received(1).DeleteAsync(existing, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task DeleteProduct_ProductWithImage_DeletesTheImageToo()
    {
        var existing = new Product { Id = Guid.NewGuid(), Sku = "X", ImageKey = "products/abc/1.png" };
        _products.GetByIdAsync(existing.Id, Arg.Any<CancellationToken>()).Returns(existing);
        _products.DeleteAsync(existing, Arg.Any<CancellationToken>()).Returns(true);
        var handler = new DeleteProductCommandHandler(_products, _images, NullLogger<DeleteProductCommandHandler>.Instance);

        await handler.Handle(new DeleteProductCommand { Id = existing.Id }, default);

        await _images.Received(1).DeleteAsync("products/abc/1.png", Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task DeleteProduct_ImageDeletionFails_StillSucceeds()
    {
        var existing = new Product { Id = Guid.NewGuid(), Sku = "X", ImageKey = "products/abc/1.png" };
        _products.GetByIdAsync(existing.Id, Arg.Any<CancellationToken>()).Returns(existing);
        _products.DeleteAsync(existing, Arg.Any<CancellationToken>()).Returns(true);
        _images.DeleteAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns<Task>(_ => throw new InvalidOperationException("s3 down"));
        var handler = new DeleteProductCommandHandler(_products, _images, NullLogger<DeleteProductCommandHandler>.Instance);

        await handler.Handle(new DeleteProductCommand { Id = existing.Id }, default);

        await _products.Received(1).DeleteAsync(existing, Arg.Any<CancellationToken>());
    }
}
