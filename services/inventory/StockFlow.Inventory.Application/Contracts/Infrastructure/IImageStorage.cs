namespace StockFlow.Inventory.Application.Contracts.Infrastructure;

public record ImageUploadTarget(string UploadUrl, DateTime ExpiresAt);

public record StoredImageInfo(long SizeBytes, string ContentType);

/// <summary>Private object storage for product images. Only object keys are persisted, never URLs.</summary>
public interface IImageStorage
{
    /// <summary>Creates a presigned PUT URL locked to the given content type.</summary>
    Task<ImageUploadTarget> CreateUploadTargetAsync(string objectKey, string contentType, TimeSpan lifetime, CancellationToken cancellationToken);

    /// <returns>The stored object's size and content type, or null when it does not exist.</returns>
    Task<StoredImageInfo?> GetInfoAsync(string objectKey, CancellationToken cancellationToken);

    /// <summary>Creates a presigned GET URL for reading an image.</summary>
    string CreateDownloadUrl(string objectKey, TimeSpan lifetime);

    Task DeleteAsync(string objectKey, CancellationToken cancellationToken);
}
