using Microsoft.EntityFrameworkCore;
using PublicaPlus.SharedKernel.Domain.Identity;
using PublicaPlus.VideoIndexing.Service.Domain.Videos;
using PublicaPlus.VideoIndexing.Service.Syntactic.Persistence;
using Xunit;

namespace PublicaPlus.VideoIndexing.Tests.Integration;

public sealed class IndexedVideoRepositoryTests
{
    private static VideoIndexingDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<VideoIndexingDbContext>()
            .UseInMemoryDatabase($"video-repo-{Guid.NewGuid():N}")
            .Options;

        return new VideoIndexingDbContext(options);
    }

    private static IndexedVideo CreateVideo(
        string courseCode,
        string conceptTitle,
        DateTimeOffset updatedAt,
        int timestampSeconds = 60) =>
        new(
            VideoIndexId.New(),
            StudentId.New(),
            courseCode,
            conceptTitle,
            "https://youtu.be/example",
            $"Aula - {conceptTitle}",
            timestampSeconds,
            "Nota de revisão",
            updatedAt);

    [Fact]
    public async Task AddAndGetByIdAsync_ShouldPersistAndRetrieveVideo()
    {
        await using var dbContext = CreateDbContext();
        var repository = new IndexedVideoRepository(dbContext);
        var video = CreateVideo("BCM0504", "Derivadas", DateTimeOffset.UtcNow);

        await repository.AddAsync(video);

        var loaded = await repository.GetByIdAsync(video.Id);
        Assert.NotNull(loaded);
        Assert.Equal(video.Id, loaded.Id);
        Assert.Equal("BCM0504", loaded.CourseCode);
        Assert.Equal("Derivadas", loaded.ConceptTitle);

        Assert.Null(await repository.GetByIdAsync(VideoIndexId.New()));
    }

    [Fact]
    public async Task ListAsync_ShouldOrderByUpdatedAtDescendingAndFilterByCourseCode()
    {
        await using var dbContext = CreateDbContext();
        var repository = new IndexedVideoRepository(dbContext);

        var older = CreateVideo("BCM0504", "Limites", DateTimeOffset.UtcNow.AddHours(-2));
        var newer = CreateVideo("MCTA015", "Grafos", DateTimeOffset.UtcNow.AddHours(-1));

        await repository.AddAsync(older);
        await repository.AddAsync(newer);

        var all = await repository.ListAsync();
        Assert.Equal(2, all.Count);
        Assert.Equal(newer.Id, all[0].Id);
        Assert.Equal(older.Id, all[1].Id);

        var filtered = await repository.ListAsync(courseCode: "  bcm0504  ");
        var single = Assert.Single(filtered);
        Assert.Equal(older.Id, single.Id);
    }

    [Fact]
    public async Task UpdateAsync_ShouldModifyExistingVideoAndReturnNotFoundWhenMissing()
    {
        await using var dbContext = CreateDbContext();
        var repository = new IndexedVideoRepository(dbContext);
        var original = CreateVideo("BCM0504", "Limites", DateTimeOffset.UtcNow.AddDays(-1), timestampSeconds: 30);

        await repository.AddAsync(original);

        var updatedPayload = CreateVideo("MCTA015", "Árvores Rubro-Negras", DateTimeOffset.UtcNow, timestampSeconds: 240);
        var result = await repository.UpdateAsync(original.Id, updatedPayload);

        Assert.True(result.IsSuccess);

        var reloaded = await repository.GetByIdAsync(original.Id);
        Assert.NotNull(reloaded);
        Assert.Equal("MCTA015", reloaded.CourseCode);
        Assert.Equal("Árvores Rubro-Negras", reloaded.ConceptTitle);
        Assert.Equal(240, reloaded.TimestampSeconds);

        var missingResult = await repository.UpdateAsync(VideoIndexId.New(), updatedPayload);
        Assert.True(missingResult.IsFailure);
    }

    [Fact]
    public async Task DeleteAsync_ShouldRemoveExistingVideoAndReturnNotFoundWhenMissing()
    {
        await using var dbContext = CreateDbContext();
        var repository = new IndexedVideoRepository(dbContext);
        var video = CreateVideo("BCM0504", "Integrais", DateTimeOffset.UtcNow);

        await repository.AddAsync(video);

        var deleteResult = await repository.DeleteAsync(video.Id);
        Assert.True(deleteResult.IsSuccess);
        Assert.Null(await repository.GetByIdAsync(video.Id));

        var missingResult = await repository.DeleteAsync(video.Id);
        Assert.True(missingResult.IsFailure);
    }
}
