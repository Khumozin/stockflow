using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using StockFlow.Inventory.Infrastructure.Storage;

namespace Inventory.Tests.Storage;

/// <summary>Presigning is computed locally, so these run without S3 or MinIO.</summary>
public class S3ImageStorageTests
{
    private static S3ImageStorage Create(string? serviceUrl = null, string? publicUrl = null) =>
        new(
            Options.Create(new S3Options
            {
                BucketName = "stockflow-product-images",
                ServiceUrl = serviceUrl,
                PublicServiceUrl = publicUrl,
                AccessKey = "AKIATEST",
                SecretKey = "secret-test-key",
            }),
            new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["Aws:Region"] = "af-south-1" }).Build());

    [Fact]
    public async Task CreateUploadTarget_ReturnsPutUrlForTheKeyThatSignsTheContentTypeAndExpiry()
    {
        var target = await Create().CreateUploadTargetAsync("products/p1/a.png", "image/png", TimeSpan.FromMinutes(5), default);

        var uri = new Uri(target.UploadUrl);
        Assert.Contains("products/p1/a.png", uri.AbsolutePath);
        Assert.Contains("stockflow-product-images", target.UploadUrl);
        Assert.Contains("X-Amz-Expires=300", uri.Query);
        Assert.Contains("content-type", Uri.UnescapeDataString(uri.Query).ToLowerInvariant());
        Assert.True(target.ExpiresAt > DateTime.UtcNow.AddMinutes(4) && target.ExpiresAt <= DateTime.UtcNow.AddMinutes(5));
    }

    [Fact]
    public async Task Presign_WithoutCustomEndpoint_UsesHttps()
    {
        var target = await Create().CreateUploadTargetAsync("products/p1/a.png", "image/png", TimeSpan.FromMinutes(5), default);

        Assert.Equal("https", new Uri(target.UploadUrl).Scheme);
    }

    [Fact]
    public void CreateDownloadUrl_ExpiresInFifteenMinutes()
    {
        var url = Create().CreateDownloadUrl("products/p1/a.png", TimeSpan.FromMinutes(15));

        Assert.Contains("X-Amz-Expires=900", url);
        Assert.Contains("products/p1/a.png", url);
    }

    [Fact]
    public async Task Presign_WithPublicServiceUrl_UsesThePublicHostPathStyle()
    {
        var storage = Create(serviceUrl: "http://minio:9000", publicUrl: "http://localhost:9000");

        var target = await storage.CreateUploadTargetAsync("products/p1/a.jpg", "image/jpeg", TimeSpan.FromMinutes(5), default);

        var uri = new Uri(target.UploadUrl);
        Assert.Equal("http", uri.Scheme);
        Assert.Equal("localhost", uri.Host);
        Assert.Equal(9000, uri.Port);
        Assert.StartsWith("/stockflow-product-images/products/p1/a.jpg", uri.AbsolutePath);
    }
}
