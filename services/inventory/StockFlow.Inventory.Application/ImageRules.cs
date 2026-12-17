namespace StockFlow.Inventory.Application;

/// <summary>Limits for product images. Angular checks the same rules before uploading.</summary>
public static class ImageRules
{
    public const long MaxSizeBytes = 2 * 1024 * 1024;

    public static readonly TimeSpan UploadUrlLifetime = TimeSpan.FromMinutes(5);
    public static readonly TimeSpan DownloadUrlLifetime = TimeSpan.FromMinutes(15);

    /// <summary>Allowed content types and the file extension used in the object key.</summary>
    public static readonly IReadOnlyDictionary<string, string> AllowedContentTypes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["image/jpeg"] = "jpg",
        ["image/png"] = "png",
        ["image/webp"] = "webp",
    };

    public static string KeyPrefix(Guid productId) => $"products/{productId}/";

    public static string NewObjectKey(Guid productId, string contentType) =>
        $"{KeyPrefix(productId)}{Guid.NewGuid()}.{AllowedContentTypes[contentType]}";
}
