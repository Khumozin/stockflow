using Amazon;
using Amazon.DynamoDBv2;
using Amazon.Runtime;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using StockFlow.Inventory.Application.Contracts.Infrastructure;
using StockFlow.Inventory.Infrastructure.Repositories;
using StockFlow.Inventory.Infrastructure.Storage;

namespace StockFlow.Inventory.Infrastructure;

public static class InfrastructureServicesRegistration
{
    public static IServiceCollection AddInfrastructureServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddSingleton<IAmazonDynamoDB>(_ => CreateDynamoDbClient(configuration));
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<ISupplierRepository, SupplierRepository>();
        services.AddSingleton<IProductRepository, ProductRepository>();
        services.AddSingleton<IStockMovementRepository, StockMovementRepository>();
        services.Configure<S3Options>(configuration.GetSection(S3Options.SectionName));
        services.AddSingleton<IImageStorage, S3ImageStorage>();
        return services;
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
