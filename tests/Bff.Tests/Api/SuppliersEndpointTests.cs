using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Bff.Tests.Support;
using Microsoft.IdentityModel.Tokens;
using NSubstitute;
using NSubstitute.ClearExtensions;
using StockFlow.Bff.Clients;
using StockFlow.Bff.Models;

namespace Bff.Tests.Api;

public class SuppliersEndpointTests : IClassFixture<BffApiFactory>
{
    private readonly BffApiFactory _factory;

    public SuppliersEndpointTests(BffApiFactory factory)
    {
        _factory = factory;
        _factory.Inventory.ClearSubstitute();
    }

    private static SupplierRequest ValidRequest() => new()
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
    [InlineData("id-token")]
    [InlineData("other-client")]
    [InlineData("wrong-issuer")]
    [InlineData("wrong-key")]
    [InlineData("expired")]
    public async Task GetSuppliers_InvalidToken_Returns401(string problem)
    {
        var token = problem switch
        {
            "id-token" => CognitoTestTokens.Create(["Admin"], tokenUse: "id"),
            "other-client" => CognitoTestTokens.Create(["Admin"], clientId: "someone-elses-app"),
            "wrong-issuer" => CognitoTestTokens.Create(["Admin"], issuer: "https://evil.example/pool"),
            "wrong-key" => CognitoTestTokens.Create(["Admin"], key: new SymmetricSecurityKey(new byte[32].Select(_ => (byte)7).ToArray())),
            _ => CognitoTestTokens.Create(["Admin"], lifetime: TimeSpan.FromMinutes(-10)),
        };
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new("Bearer", token);

        var response = await client.GetAsync("/api/suppliers");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetSuppliers_UserWithNoGroup_Returns403()
    {
        var response = await _factory.CreateClientFor("Visitor").GetAsync("/api/suppliers");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task GetSuppliers_StaffToken_ReturnsDownstreamList()
    {
        _factory.Inventory.GetSuppliersAsync(Arg.Any<CancellationToken>())
            .Returns([new SupplierResponse { Id = Guid.NewGuid(), Name = "Acme" }]);

        var response = await _factory.CreateClientFor("Staff").GetAsync("/api/suppliers");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var suppliers = await response.Content.ReadFromJsonAsync<List<SupplierResponse>>();
        Assert.Equal("Acme", Assert.Single(suppliers!).Name);
    }

    [Fact]
    public async Task PostSupplier_StaffToken_Returns403AndDoesNotCallDownstream()
    {
        var response = await _factory.CreateClientFor("Staff").PostAsJsonAsync("/api/suppliers", ValidRequest());

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        await _factory.Inventory.DidNotReceive().CreateSupplierAsync(Arg.Any<SupplierRequest>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task PostSupplier_InvalidBody_Returns400WithErrorEnvelopeAndDoesNotCallDownstream()
    {
        var request = ValidRequest();
        request.Name = "";
        request.Email = "nope";

        var response = await _factory.CreateClientFor("Admin").PostAsJsonAsync("/api/suppliers", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("ValidationException", body.GetProperty("errorType").GetString());
        var errors = body.GetProperty("errors").EnumerateArray().Select(e => e.GetString()).ToList();
        Assert.Contains("Name is required.", errors);
        Assert.Contains("Email must be a valid email address.", errors);
        await _factory.Inventory.DidNotReceive().CreateSupplierAsync(Arg.Any<SupplierRequest>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task PostSupplier_AdminToken_Returns201WithDownstreamId()
    {
        var id = Guid.NewGuid();
        _factory.Inventory.CreateSupplierAsync(Arg.Any<SupplierRequest>(), Arg.Any<CancellationToken>())
            .Returns(new CommandResponse { Id = id, Success = true });

        var response = await _factory.CreateClientFor("Admin").PostAsJsonAsync("/api/suppliers", ValidRequest());

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<CommandResponse>();
        Assert.Equal(id, body!.Id);
    }

    [Fact]
    public async Task GetSupplier_DownstreamNotFound_PassesStatusAndBodyThrough()
    {
        const string downstreamBody = """{"errorType":"NotFoundException","errorMessage":"Supplier (x) was not found.","errors":[]}""";
        _factory.Inventory.GetSupplierAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns<SupplierResponse>(_ => throw new DownstreamException(HttpStatusCode.NotFound, downstreamBody));

        var response = await _factory.CreateClientFor("Admin").GetAsync($"/api/suppliers/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(downstreamBody, await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task GetSuppliers_DownstreamUnreachable_Returns502WithGenericEnvelope()
    {
        _factory.Inventory.GetSuppliersAsync(Arg.Any<CancellationToken>())
            .Returns<List<SupplierResponse>>(_ => throw new HttpRequestException("connection refused to 10.0.0.5"));

        var response = await _factory.CreateClientFor("Admin").GetAsync("/api/suppliers");

        Assert.Equal(HttpStatusCode.BadGateway, response.StatusCode);
        var text = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain("10.0.0.5", text);
        Assert.Contains("DownstreamUnavailable", text);
    }
}
