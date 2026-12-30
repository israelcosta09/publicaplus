using System.Reflection;
using System.Security.Claims;
using System.Text;
using DbUp;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Npgsql;
using PublicaPlus.DocumentManagement.Service.Application.Controllers;
using PublicaPlus.DocumentManagement.Service.Domain.Documents;
using PublicaPlus.DocumentManagement.Service.Semantic.Storage;
using PublicaPlus.DocumentManagement.Service.Syntactic.Persistence;
using PublicaPlus.SharedKernel.Application.Identity;
using PublicaPlus.SharedKernel.Domain.Identity;
using PublicaPlus.SharedKernel.Syntactic.Persistence;
using Testcontainers.PostgreSql;
using Xunit;

namespace PublicaPlus.DocumentManagement.Tests.Integration;

public sealed class DocumentsControllerTests : IAsyncLifetime
{
    private readonly string _tempRoot = Path.Combine(Path.GetTempPath(), $"publicaplus-doc-ctrl-{Guid.NewGuid():N}");

    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder()
        .WithImage("postgres:17-alpine")
        .WithDatabase("document_management_ctrl_test")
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
        if (Directory.Exists(_tempRoot))
        {
            Directory.Delete(_tempRoot, recursive: true);
        }
    }

    private (DocumentsController Controller, DocumentManagementDbContext DbContext, BlobStorage BlobStorage, StudentId StudentId)
        CreateSut(bool authenticated = true, StudentId? explicitStudentId = null)
    {
        var studentId = explicitStudentId ?? StudentId.New();
        var studentContext = new StudentContext
        {
            CurrentStudentId = authenticated ? studentId : null
        };

        var options = new DbContextOptionsBuilder<DocumentManagementDbContext>()
            .UseNpgsql(_appConnectionString)
            .AddInterceptors(new PostgresRlsConnectionInterceptor(studentContext))
            .Options;

        var dbContext = new DocumentManagementDbContext(options);
        var repository = new StoredDocumentRepository(dbContext);

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Storage:Provider"] = "Local",
                ["Storage:LocalRootPath"] = _tempRoot
            })
            .Build();
        var blobStorage = new BlobStorage(configuration);

        var controller = new DocumentsController(repository, blobStorage, studentContext)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = authenticated
                        ? new ClaimsPrincipal(new ClaimsIdentity(
                            [new Claim("sub", studentId.Value.ToString())],
                            "TestAuth"))
                        : new ClaimsPrincipal(new ClaimsIdentity())
                }
            }
        };

        return (controller, dbContext, blobStorage, studentId);
    }

    private static IFormFile CreateFormFile(string content, string fileName, string contentType = "application/pdf")
    {
        var bytes = Encoding.UTF8.GetBytes(content);
        var stream = new MemoryStream(bytes);
        return new FormFile(stream, 0, bytes.Length, "file", fileName)
        {
            Headers = new HeaderDictionary(),
            ContentType = contentType
        };
    }

    [Fact]
    public async Task UploadGetDownloadAndDelete_ShouldCompleteFullLifecycle()
    {
        var (controller, dbContext, _, studentId) = CreateSut();
        await using var _ = dbContext;

        var file = CreateFormFile("PDF-CONTENT-TEST", "ementa.pdf", "application/pdf");

        var uploadResult = await controller.UploadAsync(file, "SYLLABUS", ttlMinutes: 60, CancellationToken.None);
        var created = Assert.IsType<CreatedResult>(uploadResult.Result);
        var uploaded = Assert.IsType<StoredDocument>(created.Value);

        Assert.Equal($"/api/v1/documents/{uploaded.Id.Value}", created.Location);
        Assert.Equal(studentId, uploaded.StudentId);
        Assert.Equal(DocumentCategory.Syllabus, uploaded.Category);
        Assert.Equal("ementa.pdf", uploaded.FileName);
        Assert.NotNull(uploaded.ExpiresAt);

        var getResult = await controller.GetByIdAsync(uploaded.Id.Value, CancellationToken.None);
        var okGet = Assert.IsType<OkObjectResult>(getResult.Result);
        Assert.Equal(uploaded.Id, Assert.IsType<StoredDocument>(okGet.Value).Id);

        var downloadResult = await controller.DownloadAsync(uploaded.Id.Value, CancellationToken.None);
        var fileStreamResult = Assert.IsType<FileStreamResult>(downloadResult);
        Assert.Equal("application/pdf", fileStreamResult.ContentType);
        Assert.Equal("ementa.pdf", fileStreamResult.FileDownloadName);
        using (var reader = new StreamReader(fileStreamResult.FileStream))
        {
            Assert.Equal("PDF-CONTENT-TEST", await reader.ReadToEndAsync());
        }

        var deleteResult = await controller.DeleteAsync(uploaded.Id.Value, CancellationToken.None);
        Assert.IsType<NoContentResult>(deleteResult);

        var afterDelete = await controller.GetByIdAsync(uploaded.Id.Value, CancellationToken.None);
        Assert.IsType<NotFoundResult>(afterDelete.Result);
    }

    [Fact]
    public async Task ListAsync_ShouldFilterByCategoryAndRejectInvalidCategory()
    {
        var (controller, dbContext, _, _) = CreateSut();
        await using var _ = dbContext;

        await controller.UploadAsync(CreateFormFile("a", "a.pdf"), "SYLLABUS", null, CancellationToken.None);
        await controller.UploadAsync(CreateFormFile("b", "b.pdf"), "EXERCISE_LIST", null, CancellationToken.None);

        var allResult = await controller.ListAsync(null, CancellationToken.None);
        var allDocs = Assert.IsAssignableFrom<IReadOnlyList<StoredDocument>>(
            Assert.IsType<OkObjectResult>(allResult.Result).Value);
        Assert.Equal(2, allDocs.Count);

        var filteredResult = await controller.ListAsync("exercise_list", CancellationToken.None);
        var filteredDocs = Assert.IsAssignableFrom<IReadOnlyList<StoredDocument>>(
            Assert.IsType<OkObjectResult>(filteredResult.Result).Value);
        var single = Assert.Single(filteredDocs);
        Assert.Equal("b.pdf", single.FileName);

        var badResult = await controller.ListAsync("INVALID_CAT", CancellationToken.None);
        Assert.IsType<BadRequestObjectResult>(badResult.Result);
    }

    [Fact]
    public async Task UploadAsync_ShouldValidateAuthenticationFileCategoryAndTtl()
    {
        var (unauthController, unauthDb, _, _) = CreateSut(authenticated: false);
        await using var _ = unauthDb;

        var unauthResult = await unauthController.UploadAsync(
            CreateFormFile("data", "doc.pdf"), "SYLLABUS", null, CancellationToken.None);
        Assert.IsType<UnauthorizedResult>(unauthResult.Result);

        var (controller, dbContext, _, _) = CreateSut(authenticated: true);
        await using var __ = dbContext;

        var nullFileResult = await controller.UploadAsync(null, "SYLLABUS", null, CancellationToken.None);
        Assert.IsType<BadRequestObjectResult>(nullFileResult.Result);

        var emptyFileResult = await controller.UploadAsync(CreateFormFile("", "empty.pdf"), "SYLLABUS", null, CancellationToken.None);
        Assert.IsType<BadRequestObjectResult>(emptyFileResult.Result);

        var invalidCatResult = await controller.UploadAsync(CreateFormFile("x", "x.pdf"), "NOPE", null, CancellationToken.None);
        Assert.IsType<BadRequestObjectResult>(invalidCatResult.Result);

        var invalidTtlResult = await controller.UploadAsync(CreateFormFile("x", "x.pdf"), "SYLLABUS", 0, CancellationToken.None);
        Assert.IsType<BadRequestObjectResult>(invalidTtlResult.Result);
    }

    [Fact]
    public async Task DownloadAndDelete_ShouldReturnNotFound_WhenDocumentOrBlobIsMissing()
    {
        var (controller, dbContext, blobStorage, _) = CreateSut();
        await using var _ = dbContext;

        Assert.IsType<NotFoundResult>(await controller.DownloadAsync(Guid.NewGuid(), CancellationToken.None));
        Assert.IsType<NotFoundResult>(await controller.DeleteAsync(Guid.NewGuid(), CancellationToken.None));
        Assert.IsType<NotFoundResult>((await controller.GetByIdAsync(Guid.NewGuid(), CancellationToken.None)).Result);

        var uploadResult = await controller.UploadAsync(CreateFormFile("hello", "hello.txt", ""), "CANVAS_SNAPSHOT", null, CancellationToken.None);
        var uploaded = Assert.IsType<StoredDocument>(Assert.IsType<CreatedResult>(uploadResult.Result).Value);
        Assert.Equal("application/octet-stream", uploaded.ContentType);

        await blobStorage.DeleteAsync(uploaded.StorageKey);

        Assert.IsType<NotFoundResult>(await controller.DownloadAsync(uploaded.Id.Value, CancellationToken.None));
    }

    [Fact]
    public async Task Controller_ShouldEnforceRowLevelSecurityBetweenTwoStudents()
    {
        var (ownerController, ownerDb, _, _) = CreateSut();
        await using var _ = ownerDb;

        var uploadResult = await ownerController.UploadAsync(
            CreateFormFile("SENSITIVE-LGPD-DOC", "historico_sigaa.pdf"), "SIGAA_TRANSCRIPT", null, CancellationToken.None);
        var uploaded = Assert.IsType<StoredDocument>(Assert.IsType<CreatedResult>(uploadResult.Result).Value);

        var (otherController, otherDb, _, _) = CreateSut();
        await using var __ = otherDb;

        Assert.IsType<NotFoundResult>((await otherController.GetByIdAsync(uploaded.Id.Value, CancellationToken.None)).Result);
        Assert.IsType<NotFoundResult>(await otherController.DownloadAsync(uploaded.Id.Value, CancellationToken.None));
        Assert.IsType<NotFoundResult>(await otherController.DeleteAsync(uploaded.Id.Value, CancellationToken.None));

        var otherListResult = await otherController.ListAsync(null, CancellationToken.None);
        var otherDocs = Assert.IsAssignableFrom<IReadOnlyList<StoredDocument>>(
            Assert.IsType<OkObjectResult>(otherListResult.Result).Value);
        Assert.Empty(otherDocs);
    }
}
