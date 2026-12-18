using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using StockFlow.Payment.Application.Contracts.Infrastructure;
using StockFlow.Payment.Infrastructure;
using StockFlow.Payment.Infrastructure.Providers;

namespace Payment.Tests.Providers;

public class ProviderSelectionTests
{
    private static IConfiguration Config(params (string Key, string Value)[] values) =>
        new ConfigurationBuilder().AddInMemoryCollection(values.ToDictionary(v => v.Key, v => (string?)v.Value)).Build();

    private static IPaymentProvider Resolve(IConfiguration config)
    {
        var services = new ServiceCollection();
        services.AddSingleton(config);
        services.AddInfrastructureServices(config);
        return services.BuildServiceProvider().GetRequiredService<IPaymentProvider>();
    }

    [Fact]
    public void Provider_NotConfigured_DefaultsToMock()
    {
        Assert.IsType<MockPaymentProvider>(Resolve(Config()));
    }

    [Fact]
    public void Provider_Stitch_UsesStitchWhenFullyConfigured()
    {
        var provider = Resolve(Config(
            ("Payments:Provider", "Stitch"),
            ("Payments:Stitch:ClientId", "id"),
            ("Payments:Stitch:ClientSecret", "secret"),
            ("Payments:Stitch:WebhookSecret", "whsec_AAAA"),
            ("Payments:Stitch:Beneficiary:Name", "Supplies"),
            ("Payments:Stitch:Beneficiary:BankId", "fnb"),
            ("Payments:Stitch:Beneficiary:AccountNumber", "123")));

        Assert.IsType<StitchPaymentProvider>(provider);
    }

    [Fact]
    public void Provider_StitchWithoutCredentials_RefusesToStartAndNamesWhatIsMissing()
    {
        var ex = Assert.Throws<InvalidOperationException>(() => Resolve(Config(("Payments:Provider", "Stitch"))));

        Assert.Contains("Payments:Stitch:ClientId", ex.Message);
        Assert.Contains("Payments:Stitch:WebhookSecret", ex.Message);
    }

    [Fact]
    public void Provider_Unknown_RefusesToStart()
    {
        Assert.Throws<InvalidOperationException>(() => Resolve(Config(("Payments:Provider", "Paypal"))));
    }
}
