using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using PublicaPlus.SharedKernel.Domain.Attributes;
using PublicaPlus.SharedKernel.Domain.Identity;

namespace PublicaPlus.DocumentManagement.Service.Domain.Documents;

[AggregateRoot]
public sealed class StoredDocument
{
    public DocumentId Id { get; set; }

    public StudentId StudentId { get; set; }

    public DocumentCategory Category { get; set; }

    [Required(ErrorMessage = "File name is required.")]
    [StringLength(255, MinimumLength = 1, ErrorMessage = "File name must be between 1 and 255 characters.")]
    public string FileName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Content type is required.")]
    [StringLength(150, MinimumLength = 1, ErrorMessage = "Content type must be between 1 and 150 characters.")]
    public string ContentType { get; set; } = string.Empty;

    [Range(0, long.MaxValue, ErrorMessage = "Size in bytes cannot be negative.")]
    public long SizeBytes { get; set; }

    [Required(ErrorMessage = "Storage key is required.")]
    [StringLength(500, MinimumLength = 1, ErrorMessage = "Storage key must be between 1 and 500 characters.")]
    public string StorageKey { get; set; } = string.Empty;

    public DateTimeOffset? ExpiresAt { get; set; }

    public DateTimeOffset? DisposedAt { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    private StoredDocument()
    {
    }

    [JsonConstructor]
    public StoredDocument(
        DocumentId id,
        StudentId studentId,
        DocumentCategory category,
        string fileName,
        string contentType,
        long sizeBytes,
        string storageKey,
        DateTimeOffset? expiresAt,
        DateTimeOffset? disposedAt,
        DateTimeOffset createdAt)
    {
        if (string.IsNullOrWhiteSpace(fileName))
        {
            throw new ArgumentException("File name is required.", nameof(fileName));
        }

        if (string.IsNullOrWhiteSpace(contentType))
        {
            throw new ArgumentException("Content type is required.", nameof(contentType));
        }

        if (sizeBytes < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(sizeBytes), "Size in bytes cannot be negative.");
        }

        if (string.IsNullOrWhiteSpace(storageKey))
        {
            throw new ArgumentException("Storage key is required.", nameof(storageKey));
        }

        Id = id;
        StudentId = studentId;
        Category = DocumentCategory.From(category.Value);
        FileName = fileName.Trim();
        ContentType = contentType.Trim();
        SizeBytes = sizeBytes;
        StorageKey = storageKey.Trim();
        ExpiresAt = expiresAt;
        DisposedAt = disposedAt;
        CreatedAt = createdAt == default ? DateTimeOffset.UtcNow : createdAt;
    }

    public void MarkDisposed()
    {
        if (DisposedAt is null)
        {
            DisposedAt = DateTimeOffset.UtcNow;
        }
    }
}
