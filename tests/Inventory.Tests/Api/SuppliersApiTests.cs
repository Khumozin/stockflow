using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Inventory.Tests.Support;
using NSubstitute;
using NSubstitute.ClearExtensions;
using StockFlow.Inventory.Application.DTOs;
using StockFlow.Inventory.Domain.Entities;

namespace Inventory.Tests.Api;

public class SuppliersApiTests : IClassFixture<InventoryApiFactory>
{
    private readonly InventoryApiFactory _factory;

    public SuppliersApiTests(InventoryApiFactory factory)
    {
        _factory = factory;
        _factory.Suppliers.ClearSubstitute();
        _factory.Products.ClearSubstitute();
    }

    private static CreateSupplierDTO ValidCreate() => new()
    {
        Name = "Acme",
        ContactName = "Jane",
        Email = "jane@acme.co.za",
        Phone = "123",
    };

    [Fact]
    public async Task GetSuppliers_NoToken_Returns401()
    {
        var response = await _factory.CreateClientFor().GetAsync("/api/suppliers");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData("wrong-audience")]
    [InlineData("wrong-issuer")]
    [InlineData("wrong-key")]
    [InlineData("expired")]
    public async Task GetSuppliers_InvalidToken_Returns401(string problem)
    {
        var token = problem switch
        {
            "wrong-audience" => TestTokens.Create(["Admin"], audience: "stockflow-payment"),
            "wrong-issuer" => TestTokens.Create(["Admin"], issuer: "someone-else"),
            "wrong-key" => TestTokens.Create(["Admin"], signingKey: "another-key-another-key-another-key-123"),
            _ => TestTokens.Create(["Admin"], lifetime: TimeSpan.FromMinutes(-10)),
        };
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new("Bearer", token);

        var response = await client.GetAsync("/api/suppliers");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetSuppliers_StaffToken_ReturnsList()
    {
        _factory.Suppliers.GetAllAsync(Arg.Any<CancellationToken>())
            .Returns(new[] { new Supplier { Id = Guid.NewGuid(), Name = "Acme" } });

        var response = await _factory.CreateClientFor("Staff").GetAsync("/api/suppliers");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var suppliers = await response.Content.ReadFromJsonAsync<List<SupplierDTO>>();
        Assert.Equal("Acme", Assert.Single(suppliers!).Name);
    }

    [Fact]
    public async Task PostSupplier_StaffToken_Returns403AndDoesNotSave()
    {
        var response = await _factory.CreateClientFor("Staff").PostAsJsonAsync("/api/suppliers", ValidCreate());

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        await _factory.Suppliers.DidNotReceive().AddAsync(Arg.Any<Supplier>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task PostSupplier_AdminToken_Returns201()
    {
        var response = await _factory.CreateClientFor("Admin").PostAsJsonAsync("/api/suppliers", ValidCreate());

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        await _factory.Suppliers.Received(1).AddAsync(Arg.Is<Supplier>(s => s.Name == "Acme"), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task PostSupplier_InvalidBody_Returns400WithErrorEnvelope()
    {
        var dto = ValidCreate();
        dto.Name = "";

        var response = await _factory.CreateClientFor("Admin").PostAsJsonAsync("/api/suppliers", dto);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("ValidationException", body.GetProperty("errorType").GetString());
        Assert.Contains("Name is required.", body.GetProperty("errors").EnumerateArray().Select(e => e.GetString()));
    }

    [Fact]
    public async Task PutSupplier_UnknownId_Returns404WithErrorEnvelope()
    {
        _factory.Suppliers.GetByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns((Supplier?)null);
        var dto = new UpdateSupplierDTO { Name = "n", ContactName = "c", Email = "a@b.co", Phone = "1" };

        var response = await _factory.CreateClientFor("Admin").PutAsJsonAsync($"/api/suppliers/{Guid.NewGuid()}", dto);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("NotFoundException", body.GetProperty("errorType").GetString());
    }

    [Fact]
    public async Task GetSuppliers_UnexpectedFailure_Returns500WithGenericMessageAndNoLeak()
    {
        _factory.Suppliers.GetAllAsync(Arg.Any<CancellationToken>())
            .Returns<IReadOnlyList<Supplier>>(_ => throw new InvalidOperationException("secret table detail"));

        var response = await _factory.CreateClientFor("Admin").GetAsync("/api/suppliers");

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        var text = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain("secret table detail", text);
        Assert.Contains("An unexpected error occurred.", text);
    }

    [Fact]
    public async Task HealthLive_NoToken_Returns200()
    {
        var response = await _factory.CreateClientFor().GetAsync("/health/live");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
