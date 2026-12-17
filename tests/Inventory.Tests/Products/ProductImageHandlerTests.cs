using Inventory.Tests.Support;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using StockFlow.Inventory.Application;
using StockFlow.Inventory.Application.Contracts.Infrastructure;
using StockFlow.Inventory.Application.DTOs;
using StockFlow.Inventory.Application.Exceptions;
using StockFlow.Inventory.Application.Features.Commands.Handlers;
using StockFlow.Inventory.Application.Features.Commands.Requests;
using StockFlow.Inventory.Application.Features.Queries.Handlers;
using StockFlow.Inventory.Application.Features.Queries.Requests;
using StockFlow.Inventory.Domain.Entities;

namespace Inventory.Tests.Products;

public class ProductImageHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 17, 10, 0, 0, TimeSpan.Zero);

    private readonly IProductRepository _products = Substitute.For<IProductRepository>();
    private readonly IImageStorage _images = Substitute.For<IImageStorage>();
    private readonly Product _product = new() { Id = Guid.NewGuid(), Name = "Widget", Sku = "W" };

    public ProductImageHandlerTests()
    {
        _products.GetByIdAsync(_product.Id, Arg.Any<CancellationToken>()).Returns(_product);
    }

    private CreateProductImageUploadUrlCommandHandler UploadHandler() => new(_products, _images);

    private ConfirmProductImageCommandHandler ConfirmHandler() =>
        new(_products, _images, new FixedTimeProvider(Now), NullLogger<ConfirmProductImageCommandHandler>.Instance);

    private string OwnKey(string name = "abc.png") => $"{ImageRules.KeyPrefix(_product.Id)}{name}";

    [Fact]
    public async Task UploadUrl_ValidRequest_ReturnsKeyUnderProductPrefixAndSignsTheContentType()
    {
        _images.CreateUploadTargetAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<TimeSpan>(), Arg.Any<CancellationToken>())
            .Returns(new ImageUploadTarget("https://s3.test/signed", Now.UtcDateTime.AddMinutes(5)));

        var result = await UploadHandler().Handle(new CreateProductImageUploadUrlCommand
        {
            ProductId = _product.Id,
            ImageUploadRequestDto = new ImageUploadRequestDTO { ContentType = "image/webp", SizeBytes = 1000 },
        }, default);

        Assert.Equal("https://s3.test/signed", result.UploadUrl);
        Assert.StartsWith($"products/{_product.Id}/", result.ObjectKey);
        Assert.EndsWith(".webp", result.ObjectKey);
        await _images.Received(1).CreateUploadTargetAsync(
            result.ObjectKey, "image/webp", TimeSpan.FromMinutes(5), Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData("image/gif", 1000)]
    [InlineData("application/pdf", 1000)]
    [InlineData("image/png", 0)]
    [InlineData("image/png", 2 * 1024 * 1024 + 1)]
    public async Task UploadUrl_DisallowedTypeOrSize_ThrowsValidationAndSignsNothing(string contentType, long size)
    {
        await Assert.ThrowsAsync<ValidationException>(() => UploadHandler().Handle(new CreateProductImageUploadUrlCommand
        {
            ProductId = _product.Id,
            ImageUploadRequestDto = new ImageUploadRequestDTO { ContentType = contentType, SizeBytes = size },
        }, default));
        await _images.DidNotReceiveWithAnyArgs().CreateUploadTargetAsync(default!, default!, default, default);
    }

    [Fact]
    public async Task UploadUrl_UnknownProduct_ThrowsNotFound()
    {
        await Assert.ThrowsAsync<NotFoundException>(() => UploadHandler().Handle(new CreateProductImageUploadUrlCommand
        {
            ProductId = Guid.NewGuid(),
            ImageUploadRequestDto = new ImageUploadRequestDTO { ContentType = "image/png", SizeBytes = 10 },
        }, default));
    }

    [Fact]
    public async Task Confirm_ValidUpload_SavesKeyAndDeletesPreviousImage()
    {
        var key = OwnKey();
        _images.GetInfoAsync(key, Arg.Any<CancellationToken>()).Returns(new StoredImageInfo(5000, "image/png"));
        _products.SetImageKeyAsync(_product.Id, key, Now.UtcDateTime, Arg.Any<CancellationToken>())
            .Returns(new ImageKeyChange("products/old/1.png"));

        await ConfirmHandler().Handle(new ConfirmProductImageCommand
        {
            ProductId = _product.Id,
            ConfirmProductImageDto = new ConfirmProductImageDTO { ObjectKey = key },
        }, default);

        await _products.Received(1).SetImageKeyAsync(_product.Id, key, Now.UtcDateTime, Arg.Any<CancellationToken>());
        await _images.Received(1).DeleteAsync("products/old/1.png", Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Confirm_FirstImage_DoesNotDeleteAnything()
    {
        var key = OwnKey();
        _images.GetInfoAsync(key, Arg.Any<CancellationToken>()).Returns(new StoredImageInfo(5000, "image/png"));
        _products.SetImageKeyAsync(_product.Id, key, Arg.Any<DateTime>(), Arg.Any<CancellationToken>())
            .Returns(new ImageKeyChange(null));

        await ConfirmHandler().Handle(new ConfirmProductImageCommand
        {
            ProductId = _product.Id,
            ConfirmProductImageDto = new ConfirmProductImageDTO { ObjectKey = key },
        }, default);

        await _images.DidNotReceive().DeleteAsync(Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Confirm_ObjectMissing_ThrowsBadRequestAndSavesNothing()
    {
        _images.GetInfoAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns((StoredImageInfo?)null);

        await Assert.ThrowsAsync<BadRequestException>(() => ConfirmHandler().Handle(new ConfirmProductImageCommand
        {
            ProductId = _product.Id,
            ConfirmProductImageDto = new ConfirmProductImageDTO { ObjectKey = OwnKey() },
        }, default));
        await _products.DidNotReceiveWithAnyArgs().SetImageKeyAsync(default, default!, default, default);
    }

    [Theory]
    [InlineData("image/gif", 1000)]
    [InlineData("text/html", 1000)]
    [InlineData("image/png", 2 * 1024 * 1024 + 1)]
    public async Task Confirm_WrongContentTypeOrOversized_DeletesTheObjectAndRejects(string contentType, long size)
    {
        var key = OwnKey();
        _images.GetInfoAsync(key, Arg.Any<CancellationToken>()).Returns(new StoredImageInfo(size, contentType));

        await Assert.ThrowsAsync<BadRequestException>(() => ConfirmHandler().Handle(new ConfirmProductImageCommand
        {
            ProductId = _product.Id,
            ConfirmProductImageDto = new ConfirmProductImageDTO { ObjectKey = key },
        }, default));

        await _images.Received(1).DeleteAsync(key, Arg.Any<CancellationToken>());
        await _products.DidNotReceiveWithAnyArgs().SetImageKeyAsync(default, default!, default, default);
    }

    [Fact]
    public async Task Confirm_KeyBelongingToAnotherProduct_ThrowsBadRequestWithoutTouchingStorage()
    {
        var foreignKey = $"{ImageRules.KeyPrefix(Guid.NewGuid())}abc.png";

        await Assert.ThrowsAsync<BadRequestException>(() => ConfirmHandler().Handle(new ConfirmProductImageCommand
        {
            ProductId = _product.Id,
            ConfirmProductImageDto = new ConfirmProductImageDTO { ObjectKey = foreignKey },
        }, default));
        await _images.DidNotReceiveWithAnyArgs().GetInfoAsync(default!, default);
        await _images.DidNotReceiveWithAnyArgs().DeleteAsync(default!, default);
    }

    [Fact]
    public async Task Confirm_PreviousImageDeletionFails_StillSucceeds()
    {
        var key = OwnKey();
        _images.GetInfoAsync(key, Arg.Any<CancellationToken>()).Returns(new StoredImageInfo(5000, "image/png"));
        _products.SetImageKeyAsync(_product.Id, key, Arg.Any<DateTime>(), Arg.Any<CancellationToken>())
            .Returns(new ImageKeyChange("products/old/1.png"));
        _images.DeleteAsync("products/old/1.png", Arg.Any<CancellationToken>())
            .Returns<Task>(_ => throw new InvalidOperationException("s3 down"));

        await ConfirmHandler().Handle(new ConfirmProductImageCommand
        {
            ProductId = _product.Id,
            ConfirmProductImageDto = new ConfirmProductImageDTO { ObjectKey = key },
        }, default);

        await _products.Received(1).SetImageKeyAsync(_product.Id, key, Arg.Any<DateTime>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GetProductList_ProductWithImage_ReturnsPresignedUrlAndOthersNull()
    {
        _products.GetAllAsync(Arg.Any<CancellationToken>()).Returns(new[]
        {
            new Product { Id = Guid.NewGuid(), Name = "A", ImageKey = "products/a/1.png" },
            new Product { Id = Guid.NewGuid(), Name = "B" },
        });
        _images.CreateDownloadUrl("products/a/1.png", TimeSpan.FromMinutes(15)).Returns("https://s3.test/get");

        var result = await new GetProductListRequestHandler(_products, _images).Handle(new GetProductListRequest(), default);

        Assert.Equal("https://s3.test/get", result.Single(p => p.Name == "A").ImageUrl);
        Assert.Null(result.Single(p => p.Name == "B").ImageUrl);
    }
}
