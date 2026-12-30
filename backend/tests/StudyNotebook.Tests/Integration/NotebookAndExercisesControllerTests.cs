using System.Reflection;
using DbUp;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using PublicaPlus.SharedKernel.Application.Identity;
using PublicaPlus.SharedKernel.Domain.Identity;
using PublicaPlus.SharedKernel.Syntactic.Persistence;
using PublicaPlus.StudyNotebook.Service.Application.Controllers;
using PublicaPlus.StudyNotebook.Service.Domain.GuidedExercises;
using PublicaPlus.StudyNotebook.Service.Domain.Notebook;
using PublicaPlus.StudyNotebook.Service.Domain.VideoBookmarks;
using PublicaPlus.StudyNotebook.Service.Semantic.OcrDiagnostic;
using PublicaPlus.StudyNotebook.Service.Syntactic.Persistence;
using Testcontainers.PostgreSql;
using Xunit;

namespace PublicaPlus.StudyNotebook.Tests.Integration;

public sealed class StudyNotebookPostgresFixture : IAsyncLifetime
{
    private PostgreSqlContainer? _container;

    public string AppConnectionString { get; private set; } = string.Empty;

    public async Task InitializeAsync()
    {
        _container = new PostgreSqlBuilder()
            .WithImage("postgres:17-alpine")
            .WithDatabase("study_notebook_test")
            .WithUsername("postgres")
            .WithPassword("postgres")
            .Build();

        await _container.StartAsync();

        var adminConnectionString = _container.GetConnectionString();
        var upgrader = DeployChanges.To
            .PostgresqlDatabase(adminConnectionString)
            .WithScriptsEmbeddedInAssembly(Assembly.Load("PublicaPlus.StudyNotebook.DbUp"))
            .LogToNowhere()
            .Build();

        var result = upgrader.PerformUpgrade();
        Assert.True(result.Successful, result.Error?.ToString());

        AppConnectionString = new NpgsqlConnectionStringBuilder(adminConnectionString)
        {
            Username = "publicaplus_app",
            Password = "publicaplus_app"
        }.ConnectionString;
    }

    public async Task DisposeAsync()
    {
        if (_container is not null)
        {
            await _container.DisposeAsync();
        }
    }
}

public sealed class NotebookAndExercisesControllerTests(StudyNotebookPostgresFixture fixture)
    : IClassFixture<StudyNotebookPostgresFixture>
{
    [Fact]
    public async Task NotebookPagesController_ShouldSupportFullCrudAndFiltering()
    {
        var studentId = StudentId.New();
        await using var dbContext = CreateDbContext(studentId);
        var controller = new NotebookPagesController(new NotebookPageRepository(dbContext));

        var page1 = new NotebookPage(
            NotebookPageId.New(),
            studentId,
            "BCM0504",
            "Integrais Definidas",
            """{"elements":[{"type":"rectangle"}]}""",
            """["\\int_a^b f(x)\\,dx"]""",
            "https://youtu.be/abc123",
            120,
            DateTimeOffset.UtcNow);

        var page2 = new NotebookPage(
            NotebookPageId.New(),
            studentId,
            "BCJ0204",
            "Energia Cinética",
            "{}",
            "[]",
            null,
            0,
            DateTimeOffset.UtcNow);

        var createResult = await controller.CreateAsync(page1, CancellationToken.None);
        var created = Assert.IsType<CreatedResult>(createResult.Result);
        Assert.Equal($"/api/v1/notebook/pages/{page1.Id.Value}", created.Location);
        await controller.CreateAsync(page2, CancellationToken.None);

        var listResult = await controller.ListAsync("bcm0504", null, CancellationToken.None);
        var listOk = Assert.IsType<OkObjectResult>(listResult.Result);
        var pages = Assert.IsAssignableFrom<IReadOnlyList<NotebookPage>>(listOk.Value);
        var single = Assert.Single(pages);
        Assert.Equal(page1.Id, single.Id);

        var updatedInput = new NotebookPage(
            page1.Id,
            studentId,
            "BCM0504",
            "Integrais Definidas e Áreas",
            """{"elements":[{"type":"ellipse"}]}""",
            """["\\int_0^1 x^2\\,dx = 1/3"]""",
            "https://youtu.be/abc123",
            245,
            DateTimeOffset.UtcNow);

        var updateResult = await controller.UpdateAsync(page1.Id.Value, updatedInput, CancellationToken.None);
        var updateOk = Assert.IsType<OkObjectResult>(updateResult.Result);
        var updated = Assert.IsType<NotebookPage>(updateOk.Value);
        Assert.Equal("Integrais Definidas e Áreas", updated.ConceptTitle);
        Assert.Equal(245, updated.VideoTimestampSeconds);

        var deleteResult = await controller.DeleteAsync(page1.Id.Value, CancellationToken.None);
        Assert.IsType<NoContentResult>(deleteResult);

        var getAfterDelete = await controller.GetByIdAsync(page1.Id.Value, CancellationToken.None);
        Assert.IsType<NotFoundResult>(getAfterDelete.Result);
    }

    [Fact]
    public async Task NotebookPagesController_ShouldEnforceRlsIsolationBetweenStudents()
    {
        var ownerStudentId = StudentId.New();
        var otherStudentId = StudentId.New();
        var page = new NotebookPage(
            NotebookPageId.New(),
            ownerStudentId,
            "BCM0504",
            "Séries de Taylor",
            "{}",
            "[]",
            null,
            0,
            DateTimeOffset.UtcNow);

        await using (var ownerDbContext = CreateDbContext(ownerStudentId))
        {
            var ownerController = new NotebookPagesController(new NotebookPageRepository(ownerDbContext));
            var created = await ownerController.CreateAsync(page, CancellationToken.None);
            Assert.IsType<CreatedResult>(created.Result);
        }

        await using (var otherDbContext = CreateDbContext(otherStudentId))
        {
            var otherController = new NotebookPagesController(new NotebookPageRepository(otherDbContext));

            var otherGet = await otherController.GetByIdAsync(page.Id.Value, CancellationToken.None);
            Assert.IsType<NotFoundResult>(otherGet.Result);

            var otherList = await otherController.ListAsync(null, null, CancellationToken.None);
            var otherListOk = Assert.IsType<OkObjectResult>(otherList.Result);
            Assert.Empty(Assert.IsAssignableFrom<IReadOnlyList<NotebookPage>>(otherListOk.Value));

            var otherDelete = await otherController.DeleteAsync(page.Id.Value, CancellationToken.None);
            Assert.IsType<NotFoundResult>(otherDelete);
        }
    }

    [Fact]
    public async Task VideoBookmarksController_ShouldSupportFullCrudAndFiltering()
    {
        var studentId = StudentId.New();
        var pageId = NotebookPageId.New();
        await using var dbContext = CreateDbContext(studentId);
        var controller = new VideoBookmarksController(new VideoBookmarkRepository(dbContext));

        var bookmark = new VideoBookmark(
            VideoBookmarkId.New(),
            studentId,
            pageId,
            "BCM0504",
            "https://youtu.be/calc01",
            "Demonstração da Regra do Produto",
            315,
            "Atenção ao sinal no segundo termo.",
            DateTimeOffset.UtcNow,
            DateTimeOffset.UtcNow);

        var createResult = await controller.CreateAsync(bookmark, CancellationToken.None);
        var created = Assert.IsType<CreatedResult>(createResult.Result);
        Assert.Equal($"/api/v1/notebook/bookmarks/{bookmark.Id.Value}", created.Location);

        var listResult = await controller.ListAsync(pageId.Value, "bcm0504", null, CancellationToken.None);
        var listOk = Assert.IsType<OkObjectResult>(listResult.Result);
        var bookmarks = Assert.IsAssignableFrom<IReadOnlyList<VideoBookmark>>(listOk.Value);
        Assert.Single(bookmarks);

        var updatedInput = new VideoBookmark(
            bookmark.Id,
            studentId,
            pageId,
            "BCM0504",
            "https://youtu.be/calc01",
            "Regra do Produto (Revisado)",
            340,
            "Revisar exemplo com exponencial.",
            bookmark.CreatedAt,
            DateTimeOffset.UtcNow);

        var updateResult = await controller.UpdateAsync(bookmark.Id.Value, updatedInput, CancellationToken.None);
        var updateOk = Assert.IsType<OkObjectResult>(updateResult.Result);
        var updated = Assert.IsType<VideoBookmark>(updateOk.Value);
        Assert.Equal("Regra do Produto (Revisado)", updated.Title);
        Assert.Equal(340, updated.TimestampSeconds);

        var deleteResult = await controller.DeleteAsync(bookmark.Id.Value, CancellationToken.None);
        Assert.IsType<NoContentResult>(deleteResult);

        var getAfterDelete = await controller.GetByIdAsync(bookmark.Id.Value, CancellationToken.None);
        Assert.IsType<NotFoundResult>(getAfterDelete.Result);
    }

    [Fact]
    public async Task VideoBookmarksController_ShouldEnforceRlsIsolationBetweenStudents()
    {
        var ownerStudentId = StudentId.New();
        var otherStudentId = StudentId.New();
        var bookmark = new VideoBookmark(
            VideoBookmarkId.New(),
            ownerStudentId,
            null,
            "BCJ0204",
            "https://youtu.be/fisica01",
            "Conservação de Momento",
            90,
            "Colisão elástica",
            DateTimeOffset.UtcNow,
            DateTimeOffset.UtcNow);

        await using (var ownerDbContext = CreateDbContext(ownerStudentId))
        {
            var ownerController = new VideoBookmarksController(new VideoBookmarkRepository(ownerDbContext));
            var created = await ownerController.CreateAsync(bookmark, CancellationToken.None);
            Assert.IsType<CreatedResult>(created.Result);
        }

        await using (var otherDbContext = CreateDbContext(otherStudentId))
        {
            var otherController = new VideoBookmarksController(new VideoBookmarkRepository(otherDbContext));

            var otherGet = await otherController.GetByIdAsync(bookmark.Id.Value, CancellationToken.None);
            Assert.IsType<NotFoundResult>(otherGet.Result);

            var otherList = await otherController.ListAsync(null, null, null, CancellationToken.None);
            var otherListOk = Assert.IsType<OkObjectResult>(otherList.Result);
            Assert.Empty(Assert.IsAssignableFrom<IReadOnlyList<VideoBookmark>>(otherListOk.Value));

            var otherDelete = await otherController.DeleteAsync(bookmark.Id.Value, CancellationToken.None);
            Assert.IsType<NotFoundResult>(otherDelete);
        }
    }

    [Fact]
    public async Task GuidedExercisesController_ShouldSupportCreateListDiagnoseAndDelete()
    {
        var studentId = StudentId.New();
        await using var dbContext = CreateDbContext(studentId);
        var controller = new GuidedExercisesController(
            new GuidedExerciseRepository(dbContext),
            new OcrDiagnosticEvaluator());

        var exercise = new GuidedExercise(
            GuidedExerciseId.New(),
            studentId,
            "BCM0504",
            "Integração por Partes",
            "Calcule a integral de x * e^x dx.",
            "Escolher u = x, dv = e^x dx, aplicar u*v - integral(v du).",
            studentAnswerText: null,
            ocrImageBase64: null,
            diagnosticFeedback: null,
            masteryStatus: "PENDING",
            updatedAt: DateTimeOffset.UtcNow);

        var createResult = await controller.CreateAsync(exercise, CancellationToken.None);
        var created = Assert.IsType<CreatedResult>(createResult.Result);
        Assert.Equal($"/api/v1/notebook/exercises/{exercise.Id.Value}", created.Location);

        var listResult = await controller.ListAsync("bcm0504", "Partes", CancellationToken.None);
        var listOk = Assert.IsType<OkObjectResult>(listResult.Result);
        var listed = Assert.IsAssignableFrom<IReadOnlyList<GuidedExercise>>(listOk.Value);
        Assert.Single(listed);

        var submission = new OcrSubmission(
            "Escolhi u = x e dv = e^x dx. Aplicando u*v - integral(v du), obtive x*e^x - e^x + C.",
            null);

        var diagnoseResult = await controller.DiagnoseAsync(exercise.Id.Value, submission, CancellationToken.None);
        var diagnoseOk = Assert.IsType<OkObjectResult>(diagnoseResult.Result);
        var diagnosed = Assert.IsType<GuidedExercise>(diagnoseOk.Value);
        Assert.Equal(submission.StudentAnswerText, diagnosed.StudentAnswerText);
        Assert.False(string.IsNullOrWhiteSpace(diagnosed.DiagnosticFeedback));
        Assert.Contains(diagnosed.MasteryStatus, GuidedExercise.AllowedMasteryStatuses);

        var deleteResult = await controller.DeleteAsync(exercise.Id.Value, CancellationToken.None);
        Assert.IsType<NoContentResult>(deleteResult);

        var listAfterDelete = await controller.ListAsync("bcm0504", null, CancellationToken.None);
        var listAfterDeleteOk = Assert.IsType<OkObjectResult>(listAfterDelete.Result);
        Assert.Empty(Assert.IsAssignableFrom<IReadOnlyList<GuidedExercise>>(listAfterDeleteOk.Value));
    }

    [Fact]
    public async Task GuidedExercisesController_ShouldEnforceRlsIsolationBetweenStudents()
    {
        var ownerStudentId = StudentId.New();
        var otherStudentId = StudentId.New();
        var exercise = new GuidedExercise(
            GuidedExerciseId.New(),
            ownerStudentId,
            "BCM0504",
            "Limites Fundamentais",
            "Calcule lim (sen x)/x quando x -> 0.",
            "Aplicar o teorema do confronto.",
            null,
            null,
            null,
            "PENDING",
            DateTimeOffset.UtcNow);

        await using (var ownerDbContext = CreateDbContext(ownerStudentId))
        {
            var ownerController = new GuidedExercisesController(
                new GuidedExerciseRepository(ownerDbContext),
                new OcrDiagnosticEvaluator());
            var created = await ownerController.CreateAsync(exercise, CancellationToken.None);
            Assert.IsType<CreatedResult>(created.Result);
        }

        await using (var otherDbContext = CreateDbContext(otherStudentId))
        {
            var otherController = new GuidedExercisesController(
                new GuidedExerciseRepository(otherDbContext),
                new OcrDiagnosticEvaluator());

            var otherList = await otherController.ListAsync(null, null, CancellationToken.None);
            var otherListOk = Assert.IsType<OkObjectResult>(otherList.Result);
            Assert.Empty(Assert.IsAssignableFrom<IReadOnlyList<GuidedExercise>>(otherListOk.Value));

            var otherDiagnose = await otherController.DiagnoseAsync(
                exercise.Id.Value,
                new OcrSubmission("Resposta de outro estudante.", null),
                CancellationToken.None);
            Assert.IsType<NotFoundResult>(otherDiagnose.Result);

            var otherDelete = await otherController.DeleteAsync(exercise.Id.Value, CancellationToken.None);
            Assert.IsType<NotFoundResult>(otherDelete);
        }
    }

    private StudyNotebookDbContext CreateDbContext(StudentId studentId)
    {
        var studentContext = new StudentContext { CurrentStudentId = studentId };
        var options = new DbContextOptionsBuilder<StudyNotebookDbContext>()
            .UseNpgsql(fixture.AppConnectionString)
            .AddInterceptors(new PostgresRlsConnectionInterceptor(studentContext))
            .Options;

        return new StudyNotebookDbContext(options);
    }
}
