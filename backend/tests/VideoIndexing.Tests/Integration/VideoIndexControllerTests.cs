using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PublicaPlus.SharedKernel.Domain.Identity;
using PublicaPlus.VideoIndexing.Service.Application.Controllers;
using PublicaPlus.VideoIndexing.Service.Domain.Videos;
using PublicaPlus.VideoIndexing.Service.Syntactic.Persistence;
using Xunit;

namespace PublicaPlus.VideoIndexing.Tests.Integration;

public sealed class VideoIndexControllerTests
{
    private static (VideoIndexController Controller, VideoIndexingDbContext DbContext, StudentId StudentId) CreateSut()
    {
        var options = new DbContextOptionsBuilder<VideoIndexingDbContext>()
            .UseInMemoryDatabase($"video-ctrl-{Guid.NewGuid():N}")
            .Options;

        var dbContext = new VideoIndexingDbContext(options);
        var repository = new IndexedVideoRepository(dbContext);
        var studentId = StudentId.New();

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
}
