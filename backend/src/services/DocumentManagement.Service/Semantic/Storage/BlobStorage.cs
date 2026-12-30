using Microsoft.Extensions.Configuration;

namespace PublicaPlus.DocumentManagement.Service.Semantic.Storage;

public sealed class BlobStorage
{
    public string Provider { get; }
    public string LocalRootPath { get; }
    public string? S3BucketName { get; }
    public string? S3Region { get; }
    public string? S3ServiceUrl { get; }

    public BlobStorage(IConfiguration configuration)
    {
        Provider = configuration["Storage:Provider"] ?? "Local";
        S3BucketName = configuration["Storage:S3:BucketName"];
        S3Region = configuration["Storage:S3:Region"];
        S3ServiceUrl = configuration["Storage:S3:ServiceUrl"];

        var configuredRoot = configuration["Storage:LocalRootPath"];
        LocalRootPath = string.IsNullOrWhiteSpace(configuredRoot)
            ? Path.Combine(Path.GetTempPath(), "publicaplus-documents")
            : configuredRoot;

        Directory.CreateDirectory(LocalRootPath);
    }

    public async Task SaveAsync(
        string storageKey,
        Stream content,
        CancellationToken cancellationToken = default)
    {
        var filePath = ResolveLocalPath(storageKey);
        var directory = Path.GetDirectoryName(filePath);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        await using var fileStream = new FileStream(
            filePath,
            FileMode.Create,
            FileAccess.Write,
            FileShare.None,
            bufferSize: 81920,
            useAsync: true);

        await content.CopyToAsync(fileStream, cancellationToken);
    }

    public Task<Stream?> ReadAsync(
        string storageKey,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var filePath = ResolveLocalPath(storageKey);
        if (!File.Exists(filePath))
        {
            return Task.FromResult<Stream?>(null);
        }

        Stream stream = new FileStream(
            filePath,
            FileMode.Open,
            FileAccess.Read,
            FileShare.Read,
            bufferSize: 81920,
            useAsync: true);

        return Task.FromResult<Stream?>(stream);
    }

    public Task DeleteAsync(
        string storageKey,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var filePath = ResolveLocalPath(storageKey);
        if (File.Exists(filePath))
        {
            File.Delete(filePath);
        }

        return Task.CompletedTask;
    }

    public string ResolveLocalPath(string storageKey)
    {
        if (string.IsNullOrWhiteSpace(storageKey))
        {
            throw new ArgumentException("Storage key is required.", nameof(storageKey));
        }

        var normalizedRelative = storageKey
            .Replace('\\', Path.DirectorySeparatorChar)
            .Replace('/', Path.DirectorySeparatorChar)
            .TrimStart(Path.DirectorySeparatorChar);

        var fullRoot = Path.GetFullPath(LocalRootPath);
        var fullTarget = Path.GetFullPath(Path.Combine(fullRoot, normalizedRelative));

        if (!fullTarget.StartsWith(fullRoot, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Invalid storage key path traversal detected.");
        }

        return fullTarget;
    }
}
