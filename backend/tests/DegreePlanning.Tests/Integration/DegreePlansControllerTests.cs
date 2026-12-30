using System.Reflection;
using DbUp;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Npgsql;
using PublicaPlus.DegreePlanning.Service.Application.Controllers;
using PublicaPlus.DegreePlanning.Service.Domain.Planning;
using PublicaPlus.DegreePlanning.Service.Semantic.Documents;
using PublicaPlus.DegreePlanning.Service.Semantic.PdfExtraction;
using PublicaPlus.DegreePlanning.Service.Syntactic.Persistence;
using PublicaPlus.SharedKernel.Application.Identity;
using PublicaPlus.SharedKernel.Domain.Identity;
using PublicaPlus.SharedKernel.Syntactic.Persistence;
using Testcontainers.PostgreSql;
using Xunit;

namespace PublicaPlus.DegreePlanning.Tests.Integration;

public sealed class DegreePlansControllerTests : IAsyncLifetime
{
    private PostgreSqlContainer _container = null!;
    private string _appConnectionString = string.Empty;

    public async Task InitializeAsync()
    {
        _container = new PostgreSqlBuilder()
            .WithImage("postgres:17-alpine")
            .WithDatabase("degree_planning_test")
            .WithUsername("postgres")
            .WithPassword("postgres")
            .Build();

        await _container.StartAsync();

        var adminConnectionString = _container.GetConnectionString();
        var dbUpAssembly = Assembly.Load("PublicaPlus.DegreePlanning.DbUp");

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
    public async Task CreateGetSummaryUpdateWithChainReallocationListAndRevertHistory_ShouldPersistEndToEnd()
    {
        var studentId = StudentId.New();

        await using var dbContext = CreateDbContext(studentId);
        var controller = CreateController(dbContext, studentId);

        var plan = new DegreePlan(
            DegreePlanId.New(),
            studentId,
            InterdisciplinaryDegree.Bct,
            "Ciencia da Computacao",
            AcademicQuarter.From("2026.1"),
            OnboardingMode.Manual,
            DateTimeOffset.UtcNow,
            null,
            []);

        plan.AddCourse(
            CourseCode.From("BCN0404-15"),
            "Funcoes de Varias Variaveis",
            AcademicQuarter.From("2026.1"),
            CourseStatus.Planned,
            null,
            CreditsTpei.From(4, 0, 0, 4));
        var failingCourse = plan.Courses[^1];

        plan.AddCourse(
            CourseCode.From("BCM0504-15"),
            "Natureza da Informacao",
            AcademicQuarter.From("2026.1"),
            CourseStatus.Completed,
            CourseGrade.From("A"),
            CreditsTpei.From(3, 0, 0, 3));

        // Fill 2026.2 with 22 credits so retaking a 4-credit course triggers overflow reallocation to 2026.3
        for (var i = 1; i <= 5; i++)
        {
            plan.AddCourse(
                CourseCode.From($"BCS010{i}-15"),
                $"Disciplina Base {i}",
                AcademicQuarter.From("2026.2"),
                CourseStatus.Planned,
                null,
                CreditsTpei.From(4, 0, 0, 4));
        }

        plan.AddCourse(
            CourseCode.From("BCS0106-15"),
            "Seminario Integrador",
            AcademicQuarter.From("2026.2"),
            CourseStatus.Planned,
            null,
            CreditsTpei.From(2, 0, 0, 2));

        // 1. CreateOrReplaceAsync (Manual onboarding)
        var createAction = await controller.CreateOrReplaceAsync(plan, CancellationToken.None);
        var created = Assert.IsType<CreatedResult>(createAction.Result);
        Assert.Equal("/api/v1/degree-plan", created.Location);
        var createdPlan = Assert.IsType<DegreePlan>(created.Value);
        Assert.Equal(plan.Id, createdPlan.Id);

        // 2. GetCurrentAsync
        var getAction = await controller.GetCurrentAsync(CancellationToken.None);
        var getOk = Assert.IsType<OkObjectResult>(getAction.Result);
        var fetchedPlan = Assert.IsType<DegreePlan>(getOk.Value);
        Assert.Equal(plan.Id, fetchedPlan.Id);
        Assert.Equal(8, fetchedPlan.Courses.Count);

        // 3. GetSummaryAsync
        var summaryAction = await controller.GetSummaryAsync(CancellationToken.None);
        var summaryOk = Assert.IsType<OkObjectResult>(summaryAction.Result);
        var summary = Assert.IsType<DegreePlanSummary>(summaryOk.Value);
        Assert.Equal(plan.Id, summary.Plan.Id);
        Assert.True(summary.Coefficients.Cr > 0);

        // 4. UpdateCourseStatusAsync -> triggers chain reallocation
        var updateAction = await controller.UpdateCourseStatusAsync(
            failingCourse.Id.Value,
            new CourseStatusUpdate(CourseStatus.Failed, CourseGrade.From("F")),
            CancellationToken.None);

        var updateOk = Assert.IsType<OkObjectResult>(updateAction.Result);
        var updatedSummary = Assert.IsType<DegreePlanSummary>(updateOk.Value);
        Assert.Contains(
            updatedSummary.Plan.Courses,
            c => c.CourseCode.Value == "BCN0404-15" && c.Status == CourseStatus.Planned && c.Quarter.Value == "2026.2");
        Assert.Contains(
            updatedSummary.Plan.Courses,
            c => c.Quarter.Value == "2026.3");

        // 5. ListHistoryAsync
        var historyAction = await controller.ListHistoryAsync(CancellationToken.None);
        var historyOk = Assert.IsType<OkObjectResult>(historyAction.Result);
        var history = Assert.IsType<List<AdjustmentHistoryEntry>>(historyOk.Value);
        var reallocationEntry = Assert.Single(history);
        Assert.Equal("REALLOCATION", reallocationEntry.ActionType);
        Assert.Equal("BCN0404-15", reallocationEntry.CourseCode.Value);

        // 6. RevertHistoryAsync
        var revertAction = await controller.RevertHistoryAsync(reallocationEntry.Id.Value, CancellationToken.None);
        var revertOk = Assert.IsType<OkObjectResult>(revertAction.Result);
        var revertedSummary = Assert.IsType<DegreePlanSummary>(revertOk.Value);
        Assert.Equal(8, revertedSummary.Plan.Courses.Count);
        Assert.DoesNotContain(revertedSummary.Plan.Courses, c => c.Quarter.Value == "2026.3");

        var revertedCourse = Assert.Single(revertedSummary.Plan.Courses, c => c.Id == failingCourse.Id);
        Assert.Equal(CourseStatus.Planned, revertedCourse.Status);
        Assert.Null(revertedCourse.Grade);

        var historyAfterRevertAction = await controller.ListHistoryAsync(CancellationToken.None);
        var historyAfterRevertOk = Assert.IsType<OkObjectResult>(historyAfterRevertAction.Result);
        var historyAfterRevert = Assert.IsType<List<AdjustmentHistoryEntry>>(historyAfterRevertOk.Value);
        Assert.Equal(2, historyAfterRevert.Count);
        Assert.Contains(historyAfterRevert, h => h.ActionType == "REVERSION");
    }

    [Fact]
    public async Task RowLevelSecurity_ShouldIsolatePlansAndHistoryBetweenStudents()
    {
        var ownerStudentId = StudentId.New();
        var otherStudentId = StudentId.New();

        await using var ownerDbContext = CreateDbContext(ownerStudentId);
        var ownerController = CreateController(ownerDbContext, ownerStudentId);

        var plan = new DegreePlan(
            DegreePlanId.New(),
            ownerStudentId,
            InterdisciplinaryDegree.Bch,
            "Economia",
            AcademicQuarter.From("2026.1"),
            OnboardingMode.Manual,
            DateTimeOffset.UtcNow,
            null,
            []);

        plan.AddCourse(
            CourseCode.From("BCH0101-15"),
            "Introducao a Economia",
            AcademicQuarter.From("2026.1"),
            CourseStatus.Planned,
            null,
            CreditsTpei.From(4, 0, 0, 4));
        var course = plan.Courses[^1];

        await ownerController.CreateOrReplaceAsync(plan, CancellationToken.None);
        await ownerController.UpdateCourseStatusAsync(
            course.Id.Value,
            new CourseStatusUpdate(CourseStatus.Cancelled, null),
            CancellationToken.None);

        var ownerHistoryOk = Assert.IsType<OkObjectResult>(
            (await ownerController.ListHistoryAsync(CancellationToken.None)).Result);
        var ownerHistory = Assert.IsType<List<AdjustmentHistoryEntry>>(ownerHistoryOk.Value);
        var ownerHistoryId = Assert.Single(ownerHistory).Id.Value;

        await using var otherDbContext = CreateDbContext(otherStudentId);
        var otherController = CreateController(otherDbContext, otherStudentId);

        Assert.IsType<NotFoundResult>((await otherController.GetCurrentAsync(CancellationToken.None)).Result);
        Assert.IsType<NotFoundResult>((await otherController.GetSummaryAsync(CancellationToken.None)).Result);
        Assert.IsType<NotFoundResult>((await otherController.UpdateCourseStatusAsync(
            course.Id.Value,
            new CourseStatusUpdate(CourseStatus.Completed, CourseGrade.From("A")),
            CancellationToken.None)).Result);
        Assert.IsType<NotFoundResult>((await otherController.RevertHistoryAsync(
            ownerHistoryId,
            CancellationToken.None)).Result);

        var otherHistoryOk = Assert.IsType<OkObjectResult>(
            (await otherController.ListHistoryAsync(CancellationToken.None)).Result);
        var otherHistory = Assert.IsType<List<AdjustmentHistoryEntry>>(otherHistoryOk.Value);
        Assert.Empty(otherHistory);
    }

    private DegreePlanningDbContext CreateDbContext(StudentId studentId)
    {
        var studentContext = new StudentContext { CurrentStudentId = studentId };
        var options = new DbContextOptionsBuilder<DegreePlanningDbContext>()
            .UseNpgsql(_appConnectionString)
            .AddInterceptors(new PostgresRlsConnectionInterceptor(studentContext))
            .Options;

        return new DegreePlanningDbContext(options);
    }

    private static DegreePlansController CreateController(DegreePlanningDbContext dbContext, StudentId studentId)
    {
        var studentContext = new StudentContext { CurrentStudentId = studentId };
        var repository = new DegreePlanRepository(dbContext, studentContext);
        var pdfTextExtractor = new PdfTextExtractor();
        var transcriptParser = new SigaaTranscriptParser();
        var coefficientsCalculator = new AcademicCoefficientsCalculator();
        var chainReallocationService = new ChainReallocationService();
        var documentStorageClient = new DocumentStorageClient(
            new HttpClient(),
            NullLogger<DocumentStorageClient>.Instance,
            new HttpContextAccessor());

        return new DegreePlansController(
            repository,
            pdfTextExtractor,
            transcriptParser,
            coefficientsCalculator,
            chainReallocationService,
            documentStorageClient,
            studentContext)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext()
            }
        };
    }
}
