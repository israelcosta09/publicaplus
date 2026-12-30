using System.Reflection;
using DbUp;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using PublicaPlus.CurriculumCatalog.Service.Application.Controllers;
using PublicaPlus.CurriculumCatalog.Service.Domain.Courses;
using PublicaPlus.CurriculumCatalog.Service.Syntactic.Persistence;
using Testcontainers.PostgreSql;
using Xunit;

namespace PublicaPlus.CurriculumCatalog.Tests.Integration;

public sealed class CatalogControllerTests : IAsyncLifetime
{
    private PostgreSqlContainer _container = null!;
    private string _appConnectionString = null!;

    public async Task InitializeAsync()
    {
        _container = new PostgreSqlBuilder()
            .WithImage("postgres:17-alpine")
            .WithDatabase("curriculum_catalog_controller_test")
            .WithUsername("postgres")
            .WithPassword("postgres")
            .Build();

        await _container.StartAsync();

        var dbUpAssembly = Assembly.Load("PublicaPlus.CurriculumCatalog.DbUp");
        var upgrader = DeployChanges.To
            .PostgresqlDatabase(_container.GetConnectionString())
            .WithScriptsEmbeddedInAssembly(dbUpAssembly)
            .Build();

        var upgradeResult = upgrader.PerformUpgrade();
        Assert.True(upgradeResult.Successful, upgradeResult.Error?.ToString());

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

    private CurriculumCatalogDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<CurriculumCatalogDbContext>()
            .UseNpgsql(_appConnectionString)
            .Options;

        return new CurriculumCatalogDbContext(options);
    }

    [Fact]
    public async Task ListAsync_ShouldReturnSeededCoursesAndApplyFilters()
    {
        await using var dbContext = CreateDbContext();
        var controller = new CatalogCoursesController(new CatalogCourseRepository(dbContext));

        var allResult = await controller.ListAsync(search: null, category: null, offeredInQuarter: null, CancellationToken.None);
        var okAll = Assert.IsType<OkObjectResult>(allResult.Result);
        var allCourses = Assert.IsAssignableFrom<IReadOnlyList<CatalogCourse>>(okAll.Value);
        Assert.NotEmpty(allCourses);
        Assert.Contains(allCourses, c => c.Code.Value == "BIS0003-15");

        var searchResult = await controller.ListAsync(search: "Bases Matematicas", category: null, offeredInQuarter: null, CancellationToken.None);
        var okSearch = Assert.IsType<OkObjectResult>(searchResult.Result);
        var searchedCourses = Assert.IsAssignableFrom<IReadOnlyList<CatalogCourse>>(okSearch.Value);
        var basesMatematicas = Assert.Single(searchedCourses);
        Assert.Equal("BIS0003-15", basesMatematicas.Code.Value);

        var categoryResult = await controller.ListAsync(search: null, category: "MANDATORY_BCT", offeredInQuarter: null, CancellationToken.None);
        var okCategory = Assert.IsType<OkObjectResult>(categoryResult.Result);
        var mandatoryCourses = Assert.IsAssignableFrom<IReadOnlyList<CatalogCourse>>(okCategory.Value);
        Assert.NotEmpty(mandatoryCourses);
        Assert.All(mandatoryCourses, c => Assert.Equal("MANDATORY_BCT", c.Category.Code));

        var quarterResult = await controller.ListAsync(search: null, category: null, offeredInQuarter: 2, CancellationToken.None);
        var okQuarter = Assert.IsType<OkObjectResult>(quarterResult.Result);
        var q2Courses = Assert.IsAssignableFrom<IReadOnlyList<CatalogCourse>>(okQuarter.Value);
        Assert.NotEmpty(q2Courses);
        Assert.All(q2Courses, c => Assert.True(c.OfferedQ2));
        Assert.DoesNotContain(q2Courses, c => c.Code.Value == "BIS0003-15");
    }

    [Fact]
    public async Task GetByCodeAsync_ShouldReturnCourseWhenFoundAndNotFoundOtherwise()
    {
        await using var dbContext = CreateDbContext();
        var controller = new CatalogCoursesController(new CatalogCourseRepository(dbContext));

        var foundResult = await controller.GetByCodeAsync("BIS0003-15", CancellationToken.None);
        var okFound = Assert.IsType<OkObjectResult>(foundResult.Result);
        var course = Assert.IsType<CatalogCourse>(okFound.Value);
        Assert.Equal("BIS0003-15", course.Code.Value);
        Assert.Equal("Bases Matematicas", course.Name);

        var missingResult = await controller.GetByCodeAsync("NONEXISTENT-99", CancellationToken.None);
        Assert.IsType<NotFoundResult>(missingResult.Result);
    }
}
