using System.Net.Sockets;
using Amazon.DynamoDBv2;
using Amazon.DynamoDBv2.Model;
using Amazon.Runtime;

namespace Inventory.Tests.Support;

/// <summary>Access to DynamoDB Local (docker compose up dynamodb-local). Tests skip when it is not running.</summary>
public static class DynamoDbLocal
{
    public static readonly string Url = Environment.GetEnvironmentVariable("DYNAMODB_LOCAL_URL") ?? "http://localhost:8000";

    private static readonly Lazy<bool> Available = new(() =>
    {
        var uri = new Uri(Url);
        try
        {
            using var client = new TcpClient();
            return client.ConnectAsync(uri.Host, uri.Port).Wait(TimeSpan.FromSeconds(1));
        }
        catch
        {
            return false;
        }
    });

    public static bool IsAvailable => Available.Value;

    public static AmazonDynamoDBClient CreateClient() =>
        new(new BasicAWSCredentials("local", "local"), new AmazonDynamoDBConfig { ServiceURL = Url });

    public static async Task EnsureTableAsync(IAmazonDynamoDB client, CreateTableRequest request)
    {
        try
        {
            await client.CreateTableAsync(request);
        }
        catch (ResourceInUseException)
        {
            // Already created by a previous run or by the compose init container.
        }
    }
}

public sealed class DynamoDbFactAttribute : FactAttribute
{
    public DynamoDbFactAttribute()
    {
        if (!DynamoDbLocal.IsAvailable)
        {
            Skip = $"DynamoDB Local is not reachable at {DynamoDbLocal.Url}. Run: docker compose up -d dynamodb-local";
        }
    }
}
