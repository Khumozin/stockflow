using Amazon;
using Amazon.DynamoDBv2;
using Amazon.Runtime;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using StockFlow.Payment.Application.Contracts.Infrastructure;
using StockFlow.Payment.Infrastructure.Providers;
using StockFlow.Payment.Infrastructure.Repositories;

namespace StockFlow.Payment.Infrastructure;

public static class InfrastructureServicesRegistration
{
    public static IServiceCollection AddInfrastructureServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddSingleton<IAmazonDynamoDB>(_ => CreateDynamoDbClient(configuration));
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<IPaymentRepository, PaymentRepository>();
        AddPaymentProvider(services, configuration);
        return services;
    }

    /// <summary>Picks the provider from <c>Payments:Provider</c> (Mock by default). Stitch must be fully configured or the service refuses to start.</summary>
    private static void AddPaymentProvider(IServiceCollection services, IConfiguration configuration)
    {
        var provider = configuration["Payments:Provider"] ?? "Mock";
        if (provider.Equals("Mock", StringComparison.OrdinalIgnoreCase))
        {
            services.AddSingleton<IPaymentProvider, MockPaymentProvider>();
            return;
        }

        if (!provider.Equals("Stitch", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException($"Payments:Provider must be 'Mock' or 'Stitch', not '{provider}'.");
        }

        var options = configuration.GetSection(StitchOptions.Section).Get<StitchOptions>() ?? new StitchOptions();
        var missing = new[]
        {
            (options.ClientId, "ClientId"),
            (options.ClientSecret, "ClientSecret"),
            (options.WebhookSecret, "WebhookSecret"),
            (options.Beneficiary.Name, "Beneficiary:Name"),
            (options.Beneficiary.BankId, "Beneficiary:BankId"),
            (options.Beneficiary.AccountNumber, "Beneficiary:AccountNumber"),
        }.Where(x => string.IsNullOrWhiteSpace(x.Item1)).Select(x => $"{StitchOptions.Section}:{x.Item2}").ToList();
        if (missing.Count > 0)
        {
            throw new InvalidOperationException($"Payments:Provider is Stitch but these settings are missing: {string.Join(", ", missing)}.");
        }

        services.Configure<StitchOptions>(configuration.GetSection(StitchOptions.Section));
        services.AddHttpClient<IPaymentProvider, StitchPaymentProvider>(client => client.Timeout = TimeSpan.FromSeconds(20));
    }

    /// <summary>
    /// Builds the DynamoDB client. A <c>DynamoDb:ServiceUrl</c> points it at DynamoDB Local;
    /// <c>Aws:AccessKeyId</c>/<c>Aws:SecretAccessKey</c> (from Vault) are used when present,
    /// otherwise the default AWS credential chain applies.
    /// </summary>
    internal static AmazonDynamoDBClient CreateDynamoDbClient(IConfiguration configuration)
    {
        var region = RegionEndpoint.GetBySystemName(configuration["Aws:Region"] ?? "af-south-1");
        var config = new AmazonDynamoDBConfig { RegionEndpoint = region };

        var serviceUrl = configuration["DynamoDb:ServiceUrl"];
        if (!string.IsNullOrWhiteSpace(serviceUrl))
        {
            config.ServiceURL = serviceUrl;
        }

        var accessKey = configuration["Aws:AccessKeyId"];
        var secretKey = configuration["Aws:SecretAccessKey"];
        return !string.IsNullOrWhiteSpace(accessKey) && !string.IsNullOrWhiteSpace(secretKey)
            ? new AmazonDynamoDBClient(new BasicAWSCredentials(accessKey, secretKey), config)
            : new AmazonDynamoDBClient(config);
    }
}
