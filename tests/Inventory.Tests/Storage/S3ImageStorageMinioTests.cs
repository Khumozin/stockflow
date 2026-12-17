using System.Net;
using System.Net.Http.Headers;
using Inventory.Tests.Support;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using StockFlow.Inventory.Infrastructure.Storage;

namespace Inventory.Tests.Storage;

/// <summary>Exercises the real presigned upload flow against MinIO.</summary>
public class S3ImageStorageMinioTests
{
    private static S3ImageStorage Create() =>
        new(
            Options.Create(new S3Options
            {
                BucketName = MinioLocal.Bucket,
                ServiceUrl = MinioLocal.Url,
                AccessKey = MinioLocal.AccessKey,
                SecretKey = MinioLocal.SecretKey,
            }),
            new ConfigurationBuilder().Build());

    private static string NewKey() => $"products/test-{Guid.NewGuid()}/image.png";

    private static async Task<HttpResponseMessage> PutAsync(string url, byte[] body, string contentType)
    {
        using var http = new HttpClient();
        var content = new ByteArrayContent(body);
        content.Headers.ContentType = new MediaTypeHeaderValue(contentType);
        return await http.PutAsync(url, content);
    }

    [MinioFact]
    public async Task PresignedPut_ThenGetInfoDownloadAndDelete_RoundTripsTheObject()
    {
        var storage = Create();
        var key = NewKey();
        var bytes = new byte[] { 1, 2, 3, 4, 5 };

        var target = await storage.CreateUploadTargetAsync(key, "image/png", TimeSpan.FromMinutes(5), default);
        var put = await PutAsync(target.UploadUrl, bytes, "image/png");
        Assert.Equal(HttpStatusCode.OK, put.StatusCode);

        var info = await storage.GetInfoAsync(key, default);
        Assert.NotNull(info);
        Assert.Equal(5, info.SizeBytes);
        Assert.Equal("image/png", info.ContentType);

        using (var http = new HttpClient())
        {
            var downloaded = await http.GetByteArrayAsync(storage.CreateDownloadUrl(key, TimeSpan.FromMinutes(15)));
            Assert.Equal(bytes, downloaded);
        }

        await storage.DeleteAsync(key, default);
        Assert.Null(await storage.GetInfoAsync(key, default));
    }

    [MinioFact]
    public async Task PresignedPut_WithDifferentContentTypeThanSigned_IsRejected()
    {
        var storage = Create();
        var key = NewKey();
        var target = await storage.CreateUploadTargetAsync(key, "image/png", TimeSpan.FromMinutes(5), default);

        var put = await PutAsync(target.UploadUrl, [1, 2, 3], "text/html");

        Assert.Equal(HttpStatusCode.Forbidden, put.StatusCode);
        Assert.Null(await storage.GetInfoAsync(key, default));
    }

    [MinioFact]
    public async Task GetInfoAsync_MissingObject_ReturnsNull()
    {
        Assert.Null(await Create().GetInfoAsync(NewKey(), default));
    }

    [MinioFact]
    public async Task PresignedPut_ExpiredUrl_IsRejected()
    {
        var storage = Create();
        var target = await storage.CreateUploadTargetAsync(NewKey(), "image/png", TimeSpan.FromSeconds(1), default);
        await Task.Delay(TimeSpan.FromSeconds(2.5));

        var put = await PutAsync(target.UploadUrl, [1], "image/png");

        Assert.Equal(HttpStatusCode.Forbidden, put.StatusCode);
    }
}
