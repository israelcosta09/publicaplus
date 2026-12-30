using System.Reflection;
using System.Security.Claims;
using DbUp;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using PublicaPlus.SharedKernel.Application.Identity;
using PublicaPlus.SharedKernel.Domain.Identity;
using PublicaPlus.SharedKernel.Syntactic.Persistence;
using PublicaPlus.VideoIndexing.Service.Application.Controllers;
using PublicaPlus.VideoIndexing.Service.Domain.Videos;
using PublicaPlus.VideoIndexing.Service.Syntactic.Persistence;
using Testcontainers.PostgreSql;
using Xunit;

namespace PublicaPlus.VideoIndexing.Tests.Integration;

public sealed class VideoIndexControllerTests : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder()
        .WithImage("postgres:17-alpine")
        .WithDatabase("video_indexing_ctrl_test")
        .WithUsername("postgres")
        .WithPassword("postgres")
        .Build();

    private string _appConnectionString = string.Empty;

    public async Task InitializeAsync()
    {
        await _container.StartAsync();

        var upgrader = DeployChanges.To
            .PostgresqlDatabase(_container.GetConnectionString())
            .WithScriptsEmbeddedInAssembly(Assembly.Load("PublicaPlus.VideoIndexing.DbUp"))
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

    private (VideoIndexController Controller, VideoIndexingDbContext DbContext, StudentId StudentId) CreateSut()
    {
        var studentId = StudentId.New();
        var studentContext = new StudentContext { CurrentStudentId = studentId };
        var options = new DbContextOptionsBuilder<VideoIndexingDbContext>()
            .UseNpgsql(_appConnectionString)
            .AddInterceptors(new PostgresRlsConnectionInterceptor(studentContext))
            .Options;

        var dbContext = new VideoIndexingDbContext(options);
        var repository = new IndexedVideoRepository(dbContext);

        var controller = new VideoIndexController(repository)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal(new ClaimsIdentity(
                        [new Claim("sub", studentId.Value.ToString())],
                        "TestAuth"))
                }
            }
        };

        return (controller, dbContext, studentId);
    }

    private static IndexedVideo CreateVideo(StudentId studentId, string courseCode, string conceptTitle) =>
        new(
            VideoIndexId.New(),
            studentId,
            courseCode,
            conceptTitle,
            "https://youtu.be/test123",
            $"Aula {conceptTitle}",
            timestampSeconds: 120,
            note: "Revisar demonstração",
            updatedAt: DateTimeOffset.UtcNow);

    [Fact]
    public async Task CreateGetListUpdateAndDelete_ShouldCompleteFullCrudLifecycle()
    {
        var (controller, dbContext, studentId) = CreateSut();
        await using var _ = dbContext;

        var video = CreateVideo(studentId, "BCM0504", "Teorema de Stokes");

        var createResult = await controller.CreateAsync(video, CancellationToken.None);
        var created = Assert.IsType<CreatedResult>(createResult.Result);
        Assert.Equal($"/api/v1/videos/index/{video.Id.Value}", created.Location);
        Assert.Equal(video.Id, Assert.IsType<IndexedVideo>(created.Value).Id);

        var getResult = await controller.GetByIdAsync(video.Id.Value, CancellationToken.None);
        var okGet = Assert.IsType<OkObjectResult>(getResult.Result);
        Assert.Equal("Teorema de Stokes", Assert.IsType<IndexedVideo>(okGet.Value).ConceptTitle);

        var listResult = await controller.ListAsync("bcm0504", null, CancellationToken.None);
        var items = Assert.IsAssignableFrom<IReadOnlyList<IndexedVideo>>(
            Assert.IsType<OkObjectResult>(listResult.Result).Value);
        Assert.Single(items);

        var updatedPayload = CreateVideo(studentId, "BCM0504", "Teorema de Green");
        var updateResult = await controller.UpdateAsync(video.Id.Value, updatedPayload, CancellationToken.None);
        var okUpdate = Assert.IsType<OkObjectResult>(updateResult.Result);
        Assert.Equal("Teorema de Green", Assert.IsType<IndexedVideo>(okUpdate.Value).ConceptTitle);

        var deleteResult = await controller.DeleteAsync(video.Id.Value, CancellationToken.None);
        Assert.IsType<NoContentResult>(deleteResult);

        var afterDelete = await controller.GetByIdAsync(video.Id.Value, CancellationToken.None);
        Assert.IsType<NotFoundResult>(afterDelete.Result);
    }

    [Fact]
    public async Task GetUpdateAndDelete_ShouldReturnNotFound_WhenVideoDoesNotExist()
    {
        var (controller, dbContext, studentId) = CreateSut();
        await using var _ = dbContext;

        var missingId = Guid.NewGuid();
        var payload = CreateVideo(studentId, "MCTA015", "Heaps");

        Assert.IsType<NotFoundResult>((await controller.GetByIdAsync(missingId, CancellationToken.None)).Result);
        Assert.IsType<NotFoundResult>((await controller.UpdateAsync(missingId, payload, CancellationToken.None)).Result);
        Assert.IsType<NotFoundResult>(await controller.DeleteAsync(missingId, CancellationToken.None));
    }

    [Fact]
    public async Task Controller_ShouldEnforceRowLevelSecurityBetweenTwoStudents()
    {
        var (ownerController, ownerDb, ownerStudentId) = CreateSut();
        await using var _ = ownerDb;

        var video = CreateVideo(ownerStudentId, "MCTA015", "Programação Dinâmica");
        var createResult = await ownerController.CreateAsync(video, CancellationToken.None);
        Assert.IsType<CreatedResult>(createResult.Result);

        var (otherController, otherDb, otherStudentId) = CreateSut();
        await using var __ = otherDb;

        Assert.IsType<NotFoundResult>((await otherController.GetByIdAsync(video.Id.Value, CancellationToken.None)).Result);
        Assert.IsType<NotFoundResult>((await otherController.UpdateAsync(
            video.Id.Value,
            CreateVideo(otherStudentId, "MCTA015", "Hijacked"),
            CancellationToken.None)).Result);
        Assert.IsType<NotFoundResult>(await otherController.DeleteAsync(video.Id.Value, CancellationToken.None));

        var otherListResult = await otherController.ListAsync(null, null, CancellationToken.None);
        var otherItems = Assert.IsAssignableFrom<IReadOnlyList<IndexedVideo>>(
            Assert.IsType<OkObjectResult>(otherListResult.Result).Value);
        Assert.Empty(otherItems);
    }
}
