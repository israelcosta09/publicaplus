using System.Reflection;
using DbUp;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Npgsql;
using PublicaPlus.CourseCuration.Service.Application.Controllers;
using PublicaPlus.CourseCuration.Service.Domain.Courses;
using PublicaPlus.CourseCuration.Service.Semantic.ConceptExtraction;
using PublicaPlus.CourseCuration.Service.Semantic.ConceptExtraction.Models;
using PublicaPlus.CourseCuration.Service.Semantic.Documents;
using PublicaPlus.CourseCuration.Service.Syntactic.Persistence;
using PublicaPlus.SharedKernel.Application.Identity;
using PublicaPlus.SharedKernel.Domain.Identity;
using PublicaPlus.SharedKernel.Syntactic.Persistence;
using Testcontainers.PostgreSql;
using Xunit;

namespace PublicaPlus.CourseCuration.Tests.Integration;

public sealed class CourseCurationControllerTests : IAsyncLifetime
{
    private PostgreSqlContainer _container = null!;
    private string _appConnectionString = string.Empty;

    public async Task InitializeAsync()
    {
        _container = new PostgreSqlBuilder()
            .WithImage("postgres:17-alpine")
            .WithDatabase("course_curation_test")
            .WithUsername("postgres")
            .WithPassword("postgres")
            .Build();

        await _container.StartAsync();

        var adminConnectionString = _container.GetConnectionString();
        var dbUpAssembly = Assembly.Load("PublicaPlus.CourseCuration.DbUp");

        var upgrader = DeployChanges.To
            .PostgresqlDatabase(adminConnectionString)
            .WithScriptsEmbeddedInAssembly(dbUpAssembly)
            .Build();

        var result = upgrader.PerformUpgrade();
        Assert.True(result.Successful, $"DbUp migration failed: {result.Error}");

        var builder = new NpgsqlConnectionStringBuilder(adminConnectionString)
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

    [Fact]
    public async Task CoursesAndConceptsCrud_ShouldPersistEndToEndInPostgresWithRls()
    {
        var studentId = StudentId.New();

        await using var dbContext = CreateDbContext(studentId);
        var controller = CreateController(dbContext);

        var courseId = CuratedCourseId.New();
        var course = new CuratedCourse(
            courseId,
            studentId,
            "BCM0504",
            "Natureza da Informacao",
            "2026.1",
            SyllabusSource.Text,
            DateTimeOffset.UtcNow,
            [
                new CourseConcept(
                    CourseConceptId.New(),
                    courseId,
                    studentId,
                    "Teoria da Informacao",
                    0,
                    confirmed: true)
            ]);

        // 1. CreateCourseAsync
        var createAction = await controller.CreateCourseAsync(course, CancellationToken.None);
        var created = Assert.IsType<CreatedResult>(createAction.Result);
        Assert.Equal($"/api/v1/course-curation/courses/{course.Id.Value}", created.Location);
        var createdCourse = Assert.IsType<CuratedCourse>(created.Value);
        Assert.Equal("BCM0504", createdCourse.CourseCode);

        // 2. ListCoursesAsync
        var listAction = await controller.ListCoursesAsync(CancellationToken.None);
        var listOk = Assert.IsType<OkObjectResult>(listAction.Result);
        var listedCourses = Assert.IsAssignableFrom<IReadOnlyList<CuratedCourse>>(listOk.Value);
        Assert.Single(listedCourses);

        // 3. GetCourseByIdAsync
        var getAction = await controller.GetCourseByIdAsync(course.Id.Value, CancellationToken.None);
        var getOk = Assert.IsType<OkObjectResult>(getAction.Result);
        var fetched = Assert.IsType<CuratedCourse>(getOk.Value);
        Assert.Equal(course.Id, fetched.Id);
        Assert.Single(fetched.Concepts);

        // 4. UpdateCourseAsync
        var updatedInput = new CuratedCourse(
            course.Id,
            studentId,
            "BCM0504-15",
            "Natureza da Informacao II",
            "2026.2",
            SyllabusSource.Manual,
            fetched.CreatedAt);
        var updateAction = await controller.UpdateCourseAsync(course.Id.Value, updatedInput, CancellationToken.None);
        var updateOk = Assert.IsType<OkObjectResult>(updateAction.Result);
        var updatedCourse = Assert.IsType<CuratedCourse>(updateOk.Value);
        Assert.Equal("BCM0504-15", updatedCourse.CourseCode);
        Assert.Equal("Natureza da Informacao II", updatedCourse.CourseName);
        Assert.Equal("2026.2", updatedCourse.Quarter);

        // 5. Concepts CRUD: AddConceptAsync -> ListConceptsAsync -> UpdateConceptAsync -> DeleteConceptAsync
        var newConcept = new CourseConcept(
            CourseConceptId.New(),
            course.Id,
            studentId,
            "Entropia de Shannon",
            1,
            confirmed: false);
        var addConceptAction = await controller.AddConceptAsync(course.Id.Value, newConcept, CancellationToken.None);
        var conceptCreated = Assert.IsType<CreatedResult>(addConceptAction.Result);
        var addedConcept = Assert.IsType<CourseConcept>(conceptCreated.Value);
        Assert.Equal("Entropia de Shannon", addedConcept.Title);

        var listConceptsAction = await controller.ListConceptsAsync(course.Id.Value, CancellationToken.None);
        var listConceptsOk = Assert.IsType<OkObjectResult>(listConceptsAction.Result);
        var concepts = Assert.IsAssignableFrom<IReadOnlyList<CourseConcept>>(listConceptsOk.Value);
        Assert.Equal(2, concepts.Count);

        var conceptUpdateInput = new CourseConcept(
            addedConcept.Id,
            course.Id,
            studentId,
            "Entropia e Codificacao",
            1,
            confirmed: true);
        var updateConceptAction = await controller.UpdateConceptAsync(
            course.Id.Value,
            addedConcept.Id.Value,
            conceptUpdateInput,
            CancellationToken.None);
        var updateConceptOk = Assert.IsType<OkObjectResult>(updateConceptAction.Result);
        var updatedConcept = Assert.IsType<CourseConcept>(updateConceptOk.Value);
        Assert.Equal("Entropia e Codificacao", updatedConcept.Title);
        Assert.True(updatedConcept.Confirmed);

        var deleteConceptAction = await controller.DeleteConceptAsync(
            course.Id.Value,
            addedConcept.Id.Value,
            CancellationToken.None);
        Assert.IsType<NoContentResult>(deleteConceptAction);

        var conceptsAfterDeleteOk = Assert.IsType<OkObjectResult>(
            (await controller.ListConceptsAsync(course.Id.Value, CancellationToken.None)).Result);
        var conceptsAfterDelete = Assert.IsAssignableFrom<IReadOnlyList<CourseConcept>>(conceptsAfterDeleteOk.Value);
        Assert.Single(conceptsAfterDelete);

        // 6. DeleteCourseAsync
        var deleteCourseAction = await controller.DeleteCourseAsync(course.Id.Value, CancellationToken.None);
        Assert.IsType<NoContentResult>(deleteCourseAction);

        var getAfterDeleteAction = await controller.GetCourseByIdAsync(course.Id.Value, CancellationToken.None);
        Assert.IsType<NotFoundResult>(getAfterDeleteAction.Result);
    }

    [Fact]
    public async Task ExtractConceptsAsync_ShouldReturnDeterministicConceptsAndRejectEmptyRequest()
    {
        var studentId = StudentId.New();

        await using var dbContext = CreateDbContext(studentId);
        var controller = CreateController(dbContext);

        var badRequestAction = await controller.ExtractConceptsAsync(
            new SyllabusExtractionRequest(null, null, null, null),
            CancellationToken.None);
        Assert.IsType<BadRequestObjectResult>(badRequestAction.Result);

        var okAction = await controller.ExtractConceptsAsync(
            new SyllabusExtractionRequest(
                CourseName: "Funcoes de Varias Variaveis",
                SyllabusText: "1. Limites e Continuidade\n2. Derivadas Parciais\n3. Integrais Multiplas",
                FileName: null,
                Base64Pdf: null),
            CancellationToken.None);
        var ok = Assert.IsType<OkObjectResult>(okAction.Result);
        var extraction = Assert.IsType<SyllabusExtractionResult>(ok.Value);
        Assert.Equal("deterministic-fallback", extraction.Provider);
        Assert.NotEmpty(extraction.Concepts);
    }

    [Fact]
    public async Task RowLevelSecurity_ShouldIsolateCoursesAndConceptsBetweenStudents()
    {
        var ownerStudentId = StudentId.New();
        var otherStudentId = StudentId.New();

        await using var ownerDbContext = CreateDbContext(ownerStudentId);
        var ownerController = CreateController(ownerDbContext);

        var courseId = CuratedCourseId.New();
        var course = new CuratedCourse(
            courseId,
            ownerStudentId,
            "BCJ0204",
            "Fenomenos Mecanicos",
            "2026.1",
            SyllabusSource.Manual,
            DateTimeOffset.UtcNow,
            [
                new CourseConcept(
                    CourseConceptId.New(),
                    courseId,
                    ownerStudentId,
                    "Leis de Newton",
                    0,
                    confirmed: true)
            ]);

        await ownerController.CreateCourseAsync(course, CancellationToken.None);

        await using var otherDbContext = CreateDbContext(otherStudentId);
        var otherController = CreateController(otherDbContext);

        var otherListOk = Assert.IsType<OkObjectResult>(
            (await otherController.ListCoursesAsync(CancellationToken.None)).Result);
        var otherCourses = Assert.IsAssignableFrom<IReadOnlyList<CuratedCourse>>(otherListOk.Value);
        Assert.Empty(otherCourses);

        Assert.IsType<NotFoundResult>(
            (await otherController.GetCourseByIdAsync(course.Id.Value, CancellationToken.None)).Result);

        var otherConceptsOk = Assert.IsType<OkObjectResult>(
            (await otherController.ListConceptsAsync(course.Id.Value, CancellationToken.None)).Result);
        var otherConcepts = Assert.IsAssignableFrom<IReadOnlyList<CourseConcept>>(otherConceptsOk.Value);
        Assert.Empty(otherConcepts);

        Assert.IsType<NotFoundResult>(
            await otherController.DeleteCourseAsync(course.Id.Value, CancellationToken.None));
    }

    private CourseCurationDbContext CreateDbContext(StudentId studentId)
    {
        var studentContext = new StudentContext { CurrentStudentId = studentId };
        var options = new DbContextOptionsBuilder<CourseCurationDbContext>()
            .UseNpgsql(_appConnectionString)
            .AddInterceptors(new PostgresRlsConnectionInterceptor(studentContext))
            .Options;

        return new CourseCurationDbContext(options);
    }

    private static CourseCurationController CreateController(CourseCurationDbContext dbContext)
    {
        var repository = new CuratedCourseRepository(dbContext);
        var configuration = new ConfigurationBuilder().Build();
        var httpClientFactory = new DummyHttpClientFactory();
        var extractor = new SyllabusConceptExtractor(
            configuration,
            httpClientFactory,
            new PdfTextExtractor(),
            new DeterministicConceptExtractor(),
            NullLogger<SyllabusConceptExtractor>.Instance);
        var documentStorageClient = new DocumentStorageClient(
            new HttpClient(),
            NullLogger<DocumentStorageClient>.Instance,
            new HttpContextAccessor());

        return new CourseCurationController(repository, extractor, documentStorageClient)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext()
            }
        };
    }

    private sealed class DummyHttpClientFactory : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new();
    }
}
