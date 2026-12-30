using Microsoft.EntityFrameworkCore;
using PublicaPlus.DocumentManagement.Service.Domain.Documents;
using PublicaPlus.DocumentManagement.Service.Syntactic.Persistence;
using PublicaPlus.SharedKernel.Domain.Identity;
using Xunit;

namespace PublicaPlus.DocumentManagement.Tests.Integration;

public sealed class StoredDocumentRepositoryTests
{
    private static DocumentManagementDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<DocumentManagementDbContext>()
            .UseInMemoryDatabase($"doc-repo-{Guid.NewGuid():N}")
            .Options;

        return new DocumentManagementDbContext(options);
    }

    private static StoredDocument CreateDocument(
        DocumentCategory category,
        string fileName,
        DateTimeOffset createdAt,
        DateTimeOffset? disposedAt = null) =>
        new(
            DocumentId.New(),
            StudentId.New(),
            category,
            fileName,
            "application/pdf",
            sizeBytes: 1024,
            storageKey: $"students/test/{Guid.NewGuid():N}/{fileName}",
            expiresAt: null,
            disposedAt: disposedAt,
            createdAt: createdAt);

    [Fact]
    public async Task AddAndGetByIdAsync_ShouldPersistAndRetrieveDocument()
    {
        await using var dbContext = CreateDbContext();
        var repository = new StoredDocumentRepository(dbContext);
        var document = CreateDocument(DocumentCategory.SigaaTranscript, "historico.pdf", DateTimeOffset.UtcNow);

        await repository.AddAsync(document);

        var loaded = await repository.GetByIdAsync(document.Id);
        Assert.NotNull(loaded);
        Assert.Equal(document.Id, loaded.Id);
        Assert.Equal("historico.pdf", loaded.FileName);
        Assert.Equal(DocumentCategory.SigaaTranscript, loaded.Category);
    }

    [Fact]
    public async Task GetByIdAsync_ShouldReturnNull_WhenMissingOrDisposed()
    {
        await using var dbContext = CreateDbContext();
        var repository = new StoredDocumentRepository(dbContext);
        var disposedDoc = CreateDocument(
            DocumentCategory.Syllabus,
            "disposed.pdf",
            DateTimeOffset.UtcNow,
            disposedAt: DateTimeOffset.UtcNow);

        await repository.AddAsync(disposedDoc);

        Assert.Null(await repository.GetByIdAsync(DocumentId.New()));
        Assert.Null(await repository.GetByIdAsync(disposedDoc.Id));
    }

    [Fact]
    public async Task ListAsync_ShouldReturnNonDisposedOrderedByCreatedAtDescendingAndFilterByCategory()
    {
        await using var dbContext = CreateDbContext();
        var repository = new StoredDocumentRepository(dbContext);

        var older = CreateDocument(DocumentCategory.Syllabus, "older.pdf", DateTimeOffset.UtcNow.AddHours(-2));
        var newer = CreateDocument(DocumentCategory.ExerciseList, "newer.pdf", DateTimeOffset.UtcNow.AddHours(-1));
        var disposed = CreateDocument(
            DocumentCategory.Syllabus,
            "disposed.pdf",
            DateTimeOffset.UtcNow,
            disposedAt: DateTimeOffset.UtcNow);

        await repository.AddAsync(older);
        await repository.AddAsync(newer);
        await repository.AddAsync(disposed);

        var all = await repository.ListAsync();
        Assert.Equal(2, all.Count);
        Assert.Equal(newer.Id, all[0].Id);
        Assert.Equal(older.Id, all[1].Id);

        var syllabi = await repository.ListAsync(DocumentCategory.Syllabus);
        var single = Assert.Single(syllabi);
        Assert.Equal(older.Id, single.Id);
    }

    [Fact]
    public async Task MarkDisposedAsync_ShouldDisposeDocumentOnceAndReturnNotFoundThereafter()
    {
        await using var dbContext = CreateDbContext();
        var repository = new StoredDocumentRepository(dbContext);
        var document = CreateDocument(DocumentCategory.CanvasSnapshot, "canvas.png", DateTimeOffset.UtcNow);

        await repository.AddAsync(document);

        var firstResult = await repository.MarkDisposedAsync(document.Id);
        Assert.True(firstResult.IsSuccess);
        Assert.Null(await repository.GetByIdAsync(document.Id));

        var secondResult = await repository.MarkDisposedAsync(document.Id);
        Assert.True(secondResult.IsFailure);

        var missingResult = await repository.MarkDisposedAsync(DocumentId.New());
        Assert.True(missingResult.IsFailure);
    }
}
