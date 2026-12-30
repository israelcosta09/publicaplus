using System.Reflection;
using DbUp;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using PublicaPlus.DocumentManagement.Service.Domain.Documents;
using PublicaPlus.DocumentManagement.Service.Syntactic.Persistence;
using PublicaPlus.SharedKernel.Application.Identity;
using PublicaPlus.SharedKernel.Domain.Identity;
using PublicaPlus.SharedKernel.Syntactic.Persistence;
using Testcontainers.PostgreSql;
using Xunit;

namespace PublicaPlus.DocumentManagement.Tests.Integration;

public sealed class StoredDocumentRepositoryTests : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder()
        .WithImage("postgres:17-alpine")
        .WithDatabase("document_management_test")
        .WithUsername("postgres")
        .WithPassword("postgres")
        .Build();

    private string _appConnectionString = string.Empty;

    public async Task InitializeAsync()
    {
        await _container.StartAsync();

        var upgrader = DeployChanges.To
            .PostgresqlDatabase(_container.GetConnectionString())
            .WithScriptsEmbeddedInAssembly(Assembly.Load("PublicaPlus.DocumentManagement.DbUp"))
            .LogToConsole()
            .Build();

        var result = upgrader.PerformUpgrade();
        Assert.True(result.Successful, result.Error?.ToString());

        var builder = new NpgsqlConnectionStringBuilder(_container.GetConnectionString())
        {
            Username = "publicaplus_app",
            Password = "publicaplus_app"
        };
        _appConnectionString = builder.ConnectionString;
    }

    public async Task DisposeAsync()
    {
        await _container.DisposeAsync();
    }

    private DocumentManagementDbContext CreateDbContext(StudentId studentId)
    {
        var studentContext = new StudentContext { CurrentStudentId = studentId };
        var options = new DbContextOptionsBuilder<DocumentManagementDbContext>()
            .UseNpgsql(_appConnectionString)
            .AddInterceptors(new PostgresRlsConnectionInterceptor(studentContext))
            .Options;

        return new DocumentManagementDbContext(options);
    }

    private static StoredDocument CreateDocument(
        StudentId studentId,
        DocumentCategory category,
        string fileName,
        DateTimeOffset createdAt,
        DateTimeOffset? disposedAt = null) =>
        new(
            DocumentId.New(),
            studentId,
            category,
            fileName,
            "application/pdf",
            sizeBytes: 1024,
            storageKey: $"students/{studentId.Value:N}/{Guid.NewGuid():N}/{fileName}",
            expiresAt: null,
            disposedAt: disposedAt,
            createdAt: createdAt);

    [Fact]
    public async Task AddAndGetByIdAsync_ShouldPersistAndRetrieveDocument()
    {
        var studentId = StudentId.New();
        await using var dbContext = CreateDbContext(studentId);
        var repository = new StoredDocumentRepository(dbContext);
        var document = CreateDocument(studentId, DocumentCategory.SigaaTranscript, "historico.pdf", DateTimeOffset.UtcNow);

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
        var studentId = StudentId.New();
        await using var dbContext = CreateDbContext(studentId);
        var repository = new StoredDocumentRepository(dbContext);
        var disposedDoc = CreateDocument(
            studentId,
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
        var studentId = StudentId.New();
        await using var dbContext = CreateDbContext(studentId);
        var repository = new StoredDocumentRepository(dbContext);

        var older = CreateDocument(studentId, DocumentCategory.Syllabus, "older.pdf", DateTimeOffset.UtcNow.AddHours(-2));
        var newer = CreateDocument(studentId, DocumentCategory.ExerciseList, "newer.pdf", DateTimeOffset.UtcNow.AddHours(-1));
        var disposed = CreateDocument(
            studentId,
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
        var studentId = StudentId.New();
        await using var dbContext = CreateDbContext(studentId);
        var repository = new StoredDocumentRepository(dbContext);
        var document = CreateDocument(studentId, DocumentCategory.CanvasSnapshot, "canvas.png", DateTimeOffset.UtcNow);

        await repository.AddAsync(document);

        var firstResult = await repository.MarkDisposedAsync(document.Id);
        Assert.True(firstResult.IsSuccess);
        Assert.Null(await repository.GetByIdAsync(document.Id));

        var secondResult = await repository.MarkDisposedAsync(document.Id);
        Assert.True(secondResult.IsFailure);

        var missingResult = await repository.MarkDisposedAsync(DocumentId.New());
        Assert.True(missingResult.IsFailure);
    }

    [Fact]
    public async Task Repository_ShouldEnforceRowLevelSecurityByStudentId()
    {
        var ownerStudentId = StudentId.New();
        var otherStudentId = StudentId.New();

        var document = CreateDocument(ownerStudentId, DocumentCategory.SigaaTranscript, "private.pdf", DateTimeOffset.UtcNow);

        await using (var ownerDbContext = CreateDbContext(ownerStudentId))
        {
            var ownerRepository = new StoredDocumentRepository(ownerDbContext);
            await ownerRepository.AddAsync(document);

            var ownerLoaded = await ownerRepository.GetByIdAsync(document.Id);
            var ownerList = await ownerRepository.ListAsync();

            Assert.NotNull(ownerLoaded);
            Assert.Equal(document.Id, ownerLoaded.Id);
            Assert.Single(ownerList);
        }

        await using (var otherDbContext = CreateDbContext(otherStudentId))
        {
            var otherRepository = new StoredDocumentRepository(otherDbContext);

            Assert.Null(await otherRepository.GetByIdAsync(document.Id));
            Assert.Empty(await otherRepository.ListAsync());

            var disposeResult = await otherRepository.MarkDisposedAsync(document.Id);
            Assert.True(disposeResult.IsFailure);
        }
    }
}
