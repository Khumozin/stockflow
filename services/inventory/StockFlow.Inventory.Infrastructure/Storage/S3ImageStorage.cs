using Amazon;
using Amazon.Runtime;
using Amazon.S3;
using Amazon.S3.Model;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using StockFlow.Inventory.Application.Contracts.Infrastructure;

namespace StockFlow.Inventory.Infrastructure.Storage;

/// <summary>S3 (or MinIO) backed <see cref="IImageStorage"/>. The bucket is private; access is via presigned URLs.</summary>
public class S3ImageStorage : IImageStorage
{
    private readonly IAmazonS3 _client;
    private readonly IAmazonS3 _signingClient;
    private readonly string _bucket;
    private readonly Protocol _signingProtocol;

    public S3ImageStorage(IOptions<S3Options> options, IConfiguration configuration)
    {
        var settings = options.Value;
        _bucket = settings.BucketName;

        // The SDK signs https URLs by default. A plain-http endpoint such as local MinIO needs http URLs.
        var signingUrl = string.IsNullOrWhiteSpace(settings.PublicServiceUrl) ? settings.ServiceUrl : settings.PublicServiceUrl;
        _signingProtocol = signingUrl is not null && signingUrl.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
            ? Protocol.HTTP
            : Protocol.HTTPS;
        _client = CreateClient(settings, configuration, settings.ServiceUrl);
        _signingClient = string.IsNullOrWhiteSpace(settings.PublicServiceUrl)
            ? _client
            : CreateClient(settings, configuration, settings.PublicServiceUrl);
    }

    public async Task<ImageUploadTarget> CreateUploadTargetAsync(
        string objectKey,
        string contentType,
        TimeSpan lifetime,
        CancellationToken cancellationToken)
    {
        var expires = DateTime.UtcNow.Add(lifetime);
        var url = await _signingClient.GetPreSignedURLAsync(new GetPreSignedUrlRequest
        {
            BucketName = _bucket,
            Key = objectKey,
            Verb = HttpVerb.PUT,
            Expires = expires,
            ContentType = contentType,
            Protocol = _signingProtocol,
        });
        return new ImageUploadTarget(url, expires);
    }

    public async Task<StoredImageInfo?> GetInfoAsync(string objectKey, CancellationToken cancellationToken)
    {
        try
        {
            var response = await _client.GetObjectMetadataAsync(_bucket, objectKey, cancellationToken);
            return new StoredImageInfo(response.ContentLength, response.Headers.ContentType ?? string.Empty);
        }
        catch (AmazonS3Exception ex) when (ex.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return null;
        }
    }

    public string CreateDownloadUrl(string objectKey, TimeSpan lifetime) =>
        _signingClient.GetPreSignedURL(new GetPreSignedUrlRequest
        {
            BucketName = _bucket,
            Key = objectKey,
            Verb = HttpVerb.GET,
            Expires = DateTime.UtcNow.Add(lifetime),
            Protocol = _signingProtocol,
        });

    public async Task DeleteAsync(string objectKey, CancellationToken cancellationToken)
    {
        await _client.DeleteObjectAsync(_bucket, objectKey, cancellationToken);
    }

    private static AmazonS3Client CreateClient(S3Options settings, IConfiguration configuration, string? serviceUrl)
    {
        var config = new AmazonS3Config
        {
            RegionEndpoint = RegionEndpoint.GetBySystemName(configuration["Aws:Region"] ?? "af-south-1"),
        };

        if (!string.IsNullOrWhiteSpace(serviceUrl))
        {
            // Custom endpoints such as MinIO need path-style addressing (host/bucket/key).
            config.ServiceURL = serviceUrl;
            config.ForcePathStyle = true;
        }

        var accessKey = settings.AccessKey ?? configuration["Aws:AccessKeyId"];
        var secretKey = settings.SecretKey ?? configuration["Aws:SecretAccessKey"];
        return !string.IsNullOrWhiteSpace(accessKey) && !string.IsNullOrWhiteSpace(secretKey)
            ? new AmazonS3Client(new BasicAWSCredentials(accessKey, secretKey), config)
            : new AmazonS3Client(config);
    }
}
