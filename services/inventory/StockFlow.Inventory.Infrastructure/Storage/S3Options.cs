namespace StockFlow.Inventory.Infrastructure.Storage;

public class S3Options
{
    public const string SectionName = "S3";

    public string BucketName { get; set; } = "stockflow-product-images";

    /// <summary>Endpoint this service uses to reach S3, for example <c>http://minio:9000</c>. Empty for AWS.</summary>
    public string? ServiceUrl { get; set; }

    /// <summary>
    /// Endpoint embedded in presigned URLs, which the browser calls. Differs from <see cref="ServiceUrl"/>
    /// when S3 is only reachable by another name from inside the network, as with MinIO in Docker.
    /// </summary>
    public string? PublicServiceUrl { get; set; }

    public string? AccessKey { get; set; }
    public string? SecretKey { get; set; }
}
