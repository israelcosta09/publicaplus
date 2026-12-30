using System.Reflection;
using DbUp;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using PublicaPlus.SharedKernel.Application.Identity;
using PublicaPlus.SharedKernel.Domain.Identity;
using PublicaPlus.SharedKernel.Syntactic.Persistence;
using PublicaPlus.VideoIndexing.Service.Domain.Videos;
using PublicaPlus.VideoIndexing.Service.Syntactic.Persistence;
using Testcontainers.PostgreSql;
using Xunit;

namespace PublicaPlus.VideoIndexing.Tests.Integration;

public sealed class IndexedVideoRepositoryTests : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder()
        .WithImage("postgres:17-alpine")
        .WithDatabase("video_indexing_test")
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

    private VideoIndexingDbContext CreateDbContext(StudentId studentId)
    {
        var studentContext = new StudentContext { CurrentStudentId = studentId };
        var options = new DbContextOptionsBuilder<VideoIndexingDbContext>()
            .UseNpgsql(_appConnectionString)
            .AddInterceptors(new PostgresRlsConnectionInterceptor(studentContext))
            .Options;

        return new VideoIndexingDbContext(options);
    }

    private static IndexedVideo CreateVideo(
        StudentId studentId,
        string courseCode,
        string conceptTitle,
        DateTimeOffset updatedAt,
        int timestampSeconds = 60) =>
        new(
            VideoIndexId.New(),
            studentId,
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
        var studentId = StudentId.New();
        await using var dbContext = CreateDbContext(studentId);
        var repository = new IndexedVideoRepository(dbContext);
        var video = CreateVideo(studentId, "BCM0504", "Derivadas", DateTimeOffset.UtcNow);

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
        var studentId = StudentId.New();
        await using var dbContext = CreateDbContext(studentId);
        var repository = new IndexedVideoRepository(dbContext);

        var older = CreateVideo(studentId, "BCM0504", "Limites", DateTimeOffset.UtcNow.AddHours(-2));
        var newer = CreateVideo(studentId, "MCTA015", "Grafos", DateTimeOffset.UtcNow.AddHours(-1));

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
        var studentId = StudentId.New();
        await using var dbContext = CreateDbContext(studentId);
        var repository = new IndexedVideoRepository(dbContext);
        var original = CreateVideo(studentId, "BCM0504", "Limites", DateTimeOffset.UtcNow.AddDays(-1), timestampSeconds: 30);

        await repository.AddAsync(original);

        var updatedPayload = CreateVideo(studentId, "MCTA015", "Árvores Rubro-Negras", DateTimeOffset.UtcNow, timestampSeconds: 240);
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
        var studentId = StudentId.New();
        await using var dbContext = CreateDbContext(studentId);
        var repository = new IndexedVideoRepository(dbContext);
        var video = CreateVideo(studentId, "BCM0504", "Integrais", DateTimeOffset.UtcNow);

        await repository.AddAsync(video);

        var deleteResult = await repository.DeleteAsync(video.Id);
        Assert.True(deleteResult.IsSuccess);
        Assert.Null(await repository.GetByIdAsync(video.Id));

        var missingResult = await repository.DeleteAsync(video.Id);
        Assert.True(missingResult.IsFailure);
    }

    [Fact]
    public async Task Repository_ShouldEnforceRowLevelSecurityByStudentId()
    {
        var ownerStudentId = StudentId.New();
        var otherStudentId = StudentId.New();

        var video = CreateVideo(ownerStudentId, "BCM0504", "Séries de Taylor", DateTimeOffset.UtcNow);

        await using (var ownerDbContext = CreateDbContext(ownerStudentId))
        {
            var ownerRepository = new IndexedVideoRepository(ownerDbContext);
            await ownerRepository.AddAsync(video);

            var ownerLoaded = await ownerRepository.GetByIdAsync(video.Id);
            var ownerList = await ownerRepository.ListAsync();

            Assert.NotNull(ownerLoaded);
            Assert.Equal(video.Id, ownerLoaded.Id);
            Assert.Single(ownerList);
        }

        await using (var otherDbContext = CreateDbContext(otherStudentId))
        {
            var otherRepository = new IndexedVideoRepository(otherDbContext);

            Assert.Null(await otherRepository.GetByIdAsync(video.Id));
            Assert.Empty(await otherRepository.ListAsync());

            var updateResult = await otherRepository.UpdateAsync(
                video.Id,
                CreateVideo(otherStudentId, "BCM0504", "Tampered", DateTimeOffset.UtcNow));
            Assert.True(updateResult.IsFailure);

            var deleteResult = await otherRepository.DeleteAsync(video.Id);
            Assert.True(deleteResult.IsFailure);
        }
    }
}
