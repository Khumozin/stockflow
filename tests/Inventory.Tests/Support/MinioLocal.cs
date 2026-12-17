using System.Net.Sockets;

namespace Inventory.Tests.Support;

/// <summary>MinIO from docker compose (port 9000). Tests skip when it is not running.</summary>
public static class MinioLocal
{
    public const string Url = "http://localhost:9000";
    public const string AccessKey = "minioadmin";
    public const string SecretKey = "minioadmin";
    public const string Bucket = "stockflow-product-images";

    private static readonly Lazy<bool> Available = new(() =>
    {
        try
        {
            using var client = new TcpClient();
            return client.ConnectAsync("localhost", 9000).Wait(TimeSpan.FromSeconds(1));
        }
        catch
        {
            return false;
        }
    });

    public static bool IsAvailable => Available.Value;
}

public sealed class MinioFactAttribute : FactAttribute
{
    public MinioFactAttribute()
    {
        if (!MinioLocal.IsAvailable)
        {
            Skip = $"MinIO is not reachable at {MinioLocal.Url}. Run: docker compose up -d minio && docker compose run --rm init";
        }
    }
}
