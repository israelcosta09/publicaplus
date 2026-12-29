namespace PublicaPlus.SharedKernel.Semantic.BlobStorage.Models;

public readonly record struct FileReference(
    string Key,
    string OriginalFileName,
    string ContentType,
    long SizeInBytes)
{
    public static FileReference Create(
        string key,
        string originalFileName,
        string contentType,
        long sizeInBytes)
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            throw new ArgumentException("File key is required.", nameof(key));
        }

        if (string.IsNullOrWhiteSpace(originalFileName))
        {
            throw new ArgumentException("Original file name is required.", nameof(originalFileName));
        }

        if (sizeInBytes < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(sizeInBytes), "File size cannot be negative.");
        }

        return new FileReference(
            key.Trim(),
            originalFileName.Trim(),
            string.IsNullOrWhiteSpace(contentType) ? "application/octet-stream" : contentType.Trim(),
            sizeInBytes);
    }
}
