using Inventory.Tests.Support;
using NSubstitute;
using StockFlow.Inventory.Application.Contracts.Infrastructure;
using StockFlow.Inventory.Application.DTOs;
using StockFlow.Inventory.Application.Exceptions;
using StockFlow.Inventory.Application.Features.Commands.Handlers;
using StockFlow.Inventory.Application.Features.Commands.Requests;
using StockFlow.Inventory.Application.Features.Queries.Handlers;
using StockFlow.Inventory.Application.Features.Queries.Requests;
using StockFlow.Inventory.Domain.Entities;

namespace Inventory.Tests.Suppliers;

public class SupplierHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 17, 10, 0, 0, TimeSpan.Zero);

    private readonly ISupplierRepository _repository = Substitute.For<ISupplierRepository>();
    private readonly IProductRepository _products = Substitute.For<IProductRepository>();
    private readonly TimeProvider _time = new FixedTimeProvider(Now);

    private static CreateSupplierDTO ValidCreate() => new()
    {
        Name = "  Acme Wholesale ",
        ContactName = "Jane Doe",
        Email = "jane@acme.co.za",
        Phone = "+27 11 555 0100",
        Address = "1 Main Rd, Johannesburg",
    };

    [Fact]
    public async Task CreateSupplier_ValidDto_SavesTrimmedSupplierAndReturnsSuccess()
    {
        var handler = new CreateSupplierCommandHandler(_repository, _time);

        var response = await handler.Handle(new CreateSupplierCommand { CreateSupplierDto = ValidCreate() }, default);

        Assert.True(response.Success);
        Assert.NotEqual(Guid.Empty, response.Id);
        await _repository.Received(1).AddAsync(
            Arg.Is<Supplier>(s => s.Id == response.Id && s.Name == "Acme Wholesale" && s.CreatedAt == Now.UtcDateTime && s.UpdatedAt == Now.UtcDateTime),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CreateSupplier_InvalidDto_ReturnsFailedResponseWithErrorsAndDoesNotSave()
    {
        var handler = new CreateSupplierCommandHandler(_repository, _time);
        var dto = ValidCreate();
        dto.Email = "not-an-email";

        var response = await handler.Handle(new CreateSupplierCommand { CreateSupplierDto = dto }, default);

        Assert.False(response.Success);
        Assert.Contains("Email must be a valid email address.", response.Errors);
        await _repository.DidNotReceive().AddAsync(Arg.Any<Supplier>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task UpdateSupplier_ExistingSupplier_KeepsCreatedAtAndBumpsUpdatedAt()
    {
        var created = Now.UtcDateTime.AddDays(-5);
        var existing = new Supplier { Id = Guid.NewGuid(), Name = "Old", CreatedAt = created, UpdatedAt = created };
        _repository.GetByIdAsync(existing.Id, Arg.Any<CancellationToken>()).Returns(existing);
        _repository.UpdateAsync(Arg.Any<Supplier>(), Arg.Any<CancellationToken>()).Returns(true);
        var handler = new UpdateSupplierCommandHandler(_repository, _time);
        var dto = new UpdateSupplierDTO
        {
            Id = existing.Id,
            Name = "New Name",
            ContactName = "Jane",
            Email = "jane@acme.co.za",
            Phone = "123",
        };

        await handler.Handle(new UpdateSupplierCommand { UpdateSupplierDto = dto }, default);

        await _repository.Received(1).UpdateAsync(
            Arg.Is<Supplier>(s => s.Name == "New Name" && s.CreatedAt == created && s.UpdatedAt == Now.UtcDateTime),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task UpdateSupplier_MissingSupplier_ThrowsNotFound()
    {
        _repository.GetByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns((Supplier?)null);
        var handler = new UpdateSupplierCommandHandler(_repository, _time);
        var dto = new UpdateSupplierDTO { Id = Guid.NewGuid(), Name = "n", ContactName = "c", Email = "a@b.co", Phone = "1" };

        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(new UpdateSupplierCommand { UpdateSupplierDto = dto }, default));
    }

    [Fact]
    public async Task UpdateSupplier_InvalidDto_ThrowsValidationExceptionWithErrors()
    {
        var handler = new UpdateSupplierCommandHandler(_repository, _time);

        var ex = await Assert.ThrowsAsync<ValidationException>(() =>
            handler.Handle(new UpdateSupplierCommand { UpdateSupplierDto = new UpdateSupplierDTO() }, default));

        Assert.Contains("Name is required.", ex.Errors);
        await _repository.DidNotReceive().UpdateAsync(Arg.Any<Supplier>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task DeleteSupplier_MissingSupplier_ThrowsNotFound()
    {
        _repository.DeleteAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns(false);
        var handler = new DeleteSupplierCommandHandler(_repository, _products);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(new DeleteSupplierCommand { Id = Guid.NewGuid() }, default));
    }

    [Fact]
    public async Task DeleteSupplier_SupplierHasProducts_ThrowsConflictAndDoesNotDelete()
    {
        var id = Guid.NewGuid();
        _products.AnyForSupplierAsync(id, Arg.Any<CancellationToken>()).Returns(true);
        var handler = new DeleteSupplierCommandHandler(_repository, _products);

        await Assert.ThrowsAsync<ConflictException>(() =>
            handler.Handle(new DeleteSupplierCommand { Id = id }, default));
        await _repository.DidNotReceive().DeleteAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GetSupplierList_MultipleSuppliers_ReturnsThemSortedByName()
    {
        _repository.GetAllAsync(Arg.Any<CancellationToken>()).Returns(new[]
        {
            new Supplier { Id = Guid.NewGuid(), Name = "zeta" },
            new Supplier { Id = Guid.NewGuid(), Name = "Alpha" },
        });
        var handler = new GetSupplierListRequestHandler(_repository);

        var result = await handler.Handle(new GetSupplierListRequest(), default);

        Assert.Equal(new[] { "Alpha", "zeta" }, result.Select(s => s.Name));
    }

    [Fact]
    public async Task GetSupplierDetail_MissingSupplier_ThrowsNotFound()
    {
        _repository.GetByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns((Supplier?)null);
        var handler = new GetSupplierDetailRequestHandler(_repository);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(new GetSupplierDetailRequest { Id = Guid.NewGuid() }, default));
    }
}
