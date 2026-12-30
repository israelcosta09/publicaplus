using System.Text;
using Microsoft.Extensions.Configuration;
using PublicaPlus.DocumentManagement.Service.Semantic.Storage;
using Xunit;

namespace PublicaPlus.DocumentManagement.Tests.Unit;

public sealed class BlobStorageEdgeCaseTests : IDisposable
{
    private readonly string _tempRoot = Path.Combine(Path.GetTempPath(), $"publicaplus-blob-edge-{Guid.NewGuid():N}");

    public void Dispose()
    {
        if (Directory.Exists(_tempRoot))
        {
            Directory.Delete(_tempRoot, recursive: true);
        }
    }

    [Fact]
    public void Constructor_ShouldBindS3AndDefaultProviderSettings()
    {
        var defaultConfig = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Storage:LocalRootPath"] = _tempRoot
            })
            .Build();

        var defaultStorage = new BlobStorage(defaultConfig);
        Assert.Equal("Local", defaultStorage.Provider);
        Assert.Equal(_tempRoot, defaultStorage.LocalRootPath);
        Assert.Null(defaultStorage.S3BucketName);

        var s3Config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Storage:Provider"] = "S3",
                ["Storage:LocalRootPath"] = _tempRoot,
                ["Storage:S3:BucketName"] = "publicaplus-docs",
                ["Storage:S3:Region"] = "sa-east-1",
                ["Storage:S3:ServiceUrl"] = "http://localhost:9000"
            })
            .Build();

        var s3Storage = new BlobStorage(s3Config);
        Assert.Equal("S3", s3Storage.Provider);
        Assert.Equal("publicaplus-docs", s3Storage.S3BucketName);
        Assert.Equal("sa-east-1", s3Storage.S3Region);
        Assert.Equal("http://localhost:9000", s3Storage.S3ServiceUrl);
    }

    [Fact]
    public void ResolveLocalPath_ShouldNormalizeSlashesAndRejectNestedTraversal()
    {
        var storage = CreateStorage();

        var normalized = storage.ResolveLocalPath("/students\\abc/file.pdf");
        Assert.StartsWith(Path.GetFullPath(_tempRoot), normalized, StringComparison.OrdinalIgnoreCase);
        Assert.EndsWith("file.pdf", normalized, StringComparison.OrdinalIgnoreCase);

        Assert.Throws<InvalidOperationException>(() => storage.ResolveLocalPath("a/b/../../../escape.txt"));
    }

    [Fact]
    public async Task SaveAsync_ShouldOverwriteExistingFile()
    {
        var storage = CreateStorage();
        var key = "overwrite/test.txt";

        await using (var s1 = new MemoryStream(Encoding.UTF8.GetBytes("version-1")))
        {
            await storage.SaveAsync(key, s1);
        }

        await using (var s2 = new MemoryStream(Encoding.UTF8.GetBytes("version-2-updated")))
        {
            await storage.SaveAsync(key, s2);
        }

        await using var read = await storage.ReadAsync(key);
        Assert.NotNull(read);
        using var reader = new StreamReader(read);
        Assert.Equal("version-2-updated", await reader.ReadToEndAsync());
    }

    [Fact]
    public async Task ReadAndDeleteAsync_ShouldRespectCancellationToken()
    {
        var storage = CreateStorage();
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        await Assert.ThrowsAsync<OperationCanceledException>(() => storage.ReadAsync("any/key.pdf", cts.Token));
        await Assert.ThrowsAsync<OperationCanceledException>(() => storage.DeleteAsync("any/key.pdf", cts.Token));
    }

    private BlobStorage CreateStorage()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Storage:Provider"] = "Local",
                ["Storage:LocalRootPath"] = _tempRoot
            })
            .Build();

        return new BlobStorage(configuration);
    }
}
