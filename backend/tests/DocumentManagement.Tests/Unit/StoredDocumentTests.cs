using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using PublicaPlus.DocumentManagement.Service.Domain.Documents;
using PublicaPlus.DocumentManagement.Service.Semantic.Storage;
using PublicaPlus.SharedKernel.Application.Formatters;
using PublicaPlus.SharedKernel.Domain.Identity;
using Xunit;

namespace PublicaPlus.DocumentManagement.Tests.Unit;

public sealed class StoredDocumentTests
{
    [Fact]
    public void Constructor_ShouldNormalizeFieldsAndPopulateDefaultCreatedAt()
    {
        var documentId = DocumentId.New();
        var studentId = StudentId.New();
        var expiresAt = DateTimeOffset.UtcNow.AddDays(30);

        var document = new StoredDocument(
            documentId,
            studentId,
            new DocumentCategory("  sigaa_transcript  "),
            "  historico.pdf  ",
            "  application/pdf  ",
            sizeBytes: 2048,
            storageKey: "  students/123/historico.pdf  ",
            expiresAt: expiresAt,
            disposedAt: null,
            createdAt: default);

        Assert.Equal(documentId, document.Id);
        Assert.Equal(studentId, document.StudentId);
        Assert.Equal(DocumentCategory.SigaaTranscript, document.Category);
        Assert.Equal("historico.pdf", document.FileName);
        Assert.Equal("application/pdf", document.ContentType);
        Assert.Equal(2048, document.SizeBytes);
        Assert.Equal("students/123/historico.pdf", document.StorageKey);
        Assert.Equal(expiresAt, document.ExpiresAt);
        Assert.Null(document.DisposedAt);
        Assert.NotEqual(default, document.CreatedAt);
    }

    [Fact]
    public void Constructor_ShouldAllowZeroSizeBytesAndPreserveExplicitCreatedAt()
    {
        var createdAt = new DateTimeOffset(2026, 1, 15, 10, 30, 0, TimeSpan.Zero);

        var document = new StoredDocument(
            DocumentId.New(),
            StudentId.New(),
            DocumentCategory.Syllabus,
            "empty.txt",
            "text/plain",
            sizeBytes: 0,
            storageKey: "docs/empty.txt",
            expiresAt: null,
            disposedAt: null,
            createdAt: createdAt);

        Assert.Equal(0, document.SizeBytes);
        Assert.Equal(createdAt, document.CreatedAt);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_ShouldThrowWhenFileNameIsEmptyOrWhitespace(string invalidFileName)
    {
        var exception = Assert.Throws<ArgumentException>(() => new StoredDocument(
            DocumentId.New(),
            StudentId.New(),
            DocumentCategory.Syllabus,
            invalidFileName,
            "application/pdf",
            sizeBytes: 100,
            storageKey: "docs/file.pdf",
            expiresAt: null,
            disposedAt: null,
            createdAt: default));

        Assert.Equal("fileName", exception.ParamName);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_ShouldThrowWhenContentTypeIsEmptyOrWhitespace(string invalidContentType)
    {
        var exception = Assert.Throws<ArgumentException>(() => new StoredDocument(
            DocumentId.New(),
            StudentId.New(),
            DocumentCategory.ExerciseList,
            "lista01.pdf",
            invalidContentType,
            sizeBytes: 100,
            storageKey: "docs/lista01.pdf",
            expiresAt: null,
            disposedAt: null,
            createdAt: default));

        Assert.Equal("contentType", exception.ParamName);
    }

    [Fact]
    public void Constructor_ShouldThrowWhenSizeBytesIsNegative()
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() => new StoredDocument(
            DocumentId.New(),
            StudentId.New(),
            DocumentCategory.CanvasSnapshot,
            "canvas.png",
            "image/png",
            sizeBytes: -1,
            storageKey: "docs/canvas.png",
            expiresAt: null,
            disposedAt: null,
            createdAt: default));

        Assert.Equal("sizeBytes", exception.ParamName);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_ShouldThrowWhenStorageKeyIsEmptyOrWhitespace(string invalidStorageKey)
    {
        var exception = Assert.Throws<ArgumentException>(() => new StoredDocument(
            DocumentId.New(),
            StudentId.New(),
            DocumentCategory.Syllabus,
            "ementa.pdf",
            "application/pdf",
            sizeBytes: 512,
            storageKey: invalidStorageKey,
            expiresAt: null,
            disposedAt: null,
            createdAt: default));

        Assert.Equal("storageKey", exception.ParamName);
    }

    [Fact]
    public void Constructor_ShouldThrowWhenCategoryIsInvalid()
    {
        Assert.Throws<ArgumentException>(() => new StoredDocument(
            DocumentId.New(),
            StudentId.New(),
            new DocumentCategory("UNKNOWN"),
            "ementa.pdf",
            "application/pdf",
            sizeBytes: 512,
            storageKey: "docs/ementa.pdf",
            expiresAt: null,
            disposedAt: null,
            createdAt: default));
    }

    [Theory]
    [InlineData("sigaa_transcript", "SIGAA_TRANSCRIPT")]
    [InlineData("  SYLLABUS  ", "SYLLABUS")]
    [InlineData("exercise_list", "EXERCISE_LIST")]
    [InlineData("Canvas_Snapshot", "CANVAS_SNAPSHOT")]
    public void DocumentCategoryFrom_ShouldNormalizeValidValues(string input, string expected)
    {
        var category = DocumentCategory.From(input);

        Assert.Equal(expected, category.Value);
        Assert.Equal(expected, category.ToString());
        Assert.True(DocumentCategory.TryParse(input, out var parsed));
        Assert.Equal(category, parsed);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("OTHER")]
    public void DocumentCategory_ShouldRejectInvalidValues(string? invalidInput)
    {
        Assert.Throws<ArgumentException>(() => DocumentCategory.From(invalidInput));
        Assert.False(DocumentCategory.TryParse(invalidInput, out _));
    }

    [Fact]
    public void DocumentId_ShouldValidateNonEmptyGuid()
    {
        var generated = DocumentId.New();
        Assert.NotEqual(Guid.Empty, generated.Value);

        Assert.Throws<ArgumentException>(() => DocumentId.From(Guid.Empty));
        Assert.False(DocumentId.TryParse(null, out _));
        Assert.False(DocumentId.TryParse(string.Empty, out _));
        Assert.False(DocumentId.TryParse(Guid.Empty.ToString(), out _));
        Assert.False(DocumentId.TryParse("not-a-guid", out _));

        var validGuid = Guid.NewGuid();
        var fromGuid = DocumentId.From(validGuid);
        Assert.Equal(validGuid, fromGuid.Value);
        Assert.Equal(validGuid.ToString(), fromGuid.ToString());

        Assert.True(DocumentId.TryParse(validGuid.ToString(), out var parsed));
        Assert.Equal(fromGuid, parsed);
    }

    [Fact]
    public void MarkDisposed_ShouldSetDisposedAtOnceForLgpdDisposal()
    {
        var document = CreateValidDocument();
        Assert.Null(document.DisposedAt);

        document.MarkDisposed();

        Assert.NotNull(document.DisposedAt);
        var firstDisposedAt = document.DisposedAt.Value;

        document.MarkDisposed();

        Assert.Equal(firstDisposedAt, document.DisposedAt);
    }

    [Fact]
    public void SingleValueObjectJsonConverter_ShouldSerializeAndDeserializeAsPureScalars()
    {
        var document = CreateValidDocument();

        var json = JsonSerializer.Serialize(document, EntityOutputFormatter.JsonOptions);

        using var doc = JsonDocument.Parse(json);
        Assert.Equal(JsonValueKind.String, doc.RootElement.GetProperty("id").ValueKind);
        Assert.Equal(JsonValueKind.String, doc.RootElement.GetProperty("studentId").ValueKind);
        Assert.Equal("SIGAA_TRANSCRIPT", doc.RootElement.GetProperty("category").GetString());
        Assert.Equal("historico.pdf", doc.RootElement.GetProperty("fileName").GetString());

        var deserialized = JsonSerializer.Deserialize<StoredDocument>(json, EntityInputFormatter.JsonOptions);

        Assert.NotNull(deserialized);
        Assert.Equal(document.Id, deserialized.Id);
        Assert.Equal(document.StudentId, deserialized.StudentId);
        Assert.Equal(document.Category, deserialized.Category);
        Assert.Equal(document.FileName, deserialized.FileName);
        Assert.Equal(document.StorageKey, deserialized.StorageKey);
    }

    [Fact]
    public async Task BlobStorage_ShouldSaveReadAndDeleteFiles()
    {
        var tempRoot = Path.Combine(Path.GetTempPath(), $"publicaplus-doc-tests-{Guid.NewGuid():N}");
        try
        {
            var storage = CreateBlobStorage(tempRoot);
            var storageKey = "students/student-1/transcripts/historico.txt";
            var payload = Encoding.UTF8.GetBytes("Publica+ LGPD document content");

            await using (var writeStream = new MemoryStream(payload))
            {
                await storage.SaveAsync(storageKey, writeStream);
            }

            await using (var readStream = await storage.ReadAsync(storageKey))
            {
                Assert.NotNull(readStream);
                using var memory = new MemoryStream();
                await readStream.CopyToAsync(memory);
                Assert.Equal(payload, memory.ToArray());
            }

            await storage.DeleteAsync(storageKey);

            var afterDelete = await storage.ReadAsync(storageKey);
            Assert.Null(afterDelete);

            // Deleting a non-existent key should be a safe no-op.
            await storage.DeleteAsync(storageKey);
        }
        finally
        {
            if (Directory.Exists(tempRoot))
            {
                Directory.Delete(tempRoot, recursive: true);
            }
        }
    }

    [Fact]
    public async Task BlobStorage_ReadAsync_ShouldReturnNullWhenFileDoesNotExist()
    {
        var tempRoot = Path.Combine(Path.GetTempPath(), $"publicaplus-doc-tests-{Guid.NewGuid():N}");
        try
        {
            var storage = CreateBlobStorage(tempRoot);

            var result = await storage.ReadAsync("missing/file.pdf");

            Assert.Null(result);
        }
        finally
        {
            if (Directory.Exists(tempRoot))
            {
                Directory.Delete(tempRoot, recursive: true);
            }
        }
    }

    [Fact]
    public void BlobStorage_ResolveLocalPath_ShouldRejectEmptyKeyAndPathTraversal()
    {
        var tempRoot = Path.Combine(Path.GetTempPath(), $"publicaplus-doc-tests-{Guid.NewGuid():N}");
        try
        {
            var storage = CreateBlobStorage(tempRoot);

            Assert.Throws<ArgumentException>(() => storage.ResolveLocalPath(""));
            Assert.Throws<ArgumentException>(() => storage.ResolveLocalPath("   "));
            Assert.Throws<InvalidOperationException>(() => storage.ResolveLocalPath("../outside.txt"));
        }
        finally
        {
            if (Directory.Exists(tempRoot))
            {
                Directory.Delete(tempRoot, recursive: true);
            }
        }
    }

    private static StoredDocument CreateValidDocument() =>
        new(
            DocumentId.New(),
            StudentId.New(),
            DocumentCategory.SigaaTranscript,
            "historico.pdf",
            "application/pdf",
            sizeBytes: 1024,
            storageKey: "students/123/historico.pdf",
            expiresAt: DateTimeOffset.UtcNow.AddDays(7),
            disposedAt: null,
            createdAt: DateTimeOffset.UtcNow);

    private static BlobStorage CreateBlobStorage(string localRootPath)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Storage:Provider"] = "Local",
                ["Storage:LocalRootPath"] = localRootPath
            })
            .Build();

        return new BlobStorage(configuration);
    }
}
