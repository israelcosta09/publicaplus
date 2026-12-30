using System.Reflection;
using DbUp;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using PublicaPlus.ReviewReminders.Service.Application.Controllers;
using PublicaPlus.ReviewReminders.Service.Domain.ExamReview;
using PublicaPlus.ReviewReminders.Service.Domain.MindMap;
using PublicaPlus.ReviewReminders.Service.Syntactic.Persistence;
using PublicaPlus.SharedKernel.Application.Identity;
using PublicaPlus.SharedKernel.Domain.Identity;
using PublicaPlus.SharedKernel.Syntactic.Persistence;
using Testcontainers.PostgreSql;
using Xunit;

namespace PublicaPlus.ReviewReminders.Tests.Integration;

public sealed class MindMapAndExamReviewControllerTests : IAsyncLifetime
{
    private PostgreSqlContainer _container = null!;
    private string _appConnectionString = null!;

    public async Task InitializeAsync()
    {
        _container = new PostgreSqlBuilder()
            .WithImage("postgres:17-alpine")
            .WithDatabase("review_reminders_controller_test")
            .WithUsername("postgres")
            .WithPassword("postgres")
            .Build();

        await _container.StartAsync();

        var dbUpAssembly = Assembly.Load("PublicaPlus.ReviewReminders.DbUp");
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

    private ReviewRemindersDbContext CreateDbContext(StudentId studentId)
    {
        var studentContext = new StudentContext { CurrentStudentId = studentId };
        var options = new DbContextOptionsBuilder<ReviewRemindersDbContext>()
            .UseNpgsql(_appConnectionString)
            .AddInterceptors(new PostgresRlsConnectionInterceptor(studentContext))
            .Options;

        return new ReviewRemindersDbContext(options);
    }

    [Fact]
    public async Task MindMapController_ShouldPerformCrudAndEnforceRls()
    {
        var studentA = StudentId.New();
        var studentB = StudentId.New();

        var rootId = MindMapNodeId.New();
        var childId = MindMapNodeId.New();

        await using (var dbContextA = CreateDbContext(studentA))
        {
            var controllerA = new MindMapController(new MindMapRepository(dbContextA));

            var rootNode = new MindMapNode(
                rootId,
                studentA,
                "BIS0003-15",
                "Limits and Continuity",
                parentNodeId: null,
                MasteryStatus.InProgress,
                "Core calculus foundations.",
                DateTimeOffset.UtcNow);

            var createRootResult = await controllerA.CreateNodeAsync(rootNode, CancellationToken.None);
            var createdRoot = Assert.IsType<CreatedResult>(createRootResult.Result);
            var createdRootNode = Assert.IsType<MindMapNode>(createdRoot.Value);
            Assert.Equal(rootId, createdRootNode.Id);

            var childNode = new MindMapNode(
                childId,
                studentA,
                "BIS0003-15",
                "Epsilon-Delta Definition",
                parentNodeId: rootId,
                MasteryStatus.Gap,
                "Practice proofs.",
                DateTimeOffset.UtcNow);

            var createChildResult = await controllerA.CreateNodeAsync(childNode, CancellationToken.None);
            Assert.IsType<CreatedResult>(createChildResult.Result);

            var listAllResult = await controllerA.ListNodesAsync(courseCode: null, CancellationToken.None);
            var okAll = Assert.IsType<OkObjectResult>(listAllResult.Result);
            var allNodes = Assert.IsAssignableFrom<IReadOnlyList<MindMapNode>>(okAll.Value);
            Assert.Equal(2, allNodes.Count);

            var listFilteredResult = await controllerA.ListNodesAsync(courseCode: "BIS0003-15", CancellationToken.None);
            var okFiltered = Assert.IsType<OkObjectResult>(listFilteredResult.Result);
            var filteredNodes = Assert.IsAssignableFrom<IReadOnlyList<MindMapNode>>(okFiltered.Value);
            Assert.Equal(2, filteredNodes.Count);

            var updatedPayload = new MindMapNode(
                childId,
                studentA,
                "BIS0003-15",
                "Epsilon-Delta Proofs",
                parentNodeId: rootId,
                MasteryStatus.Solid,
                "Completed all exercises.",
                DateTimeOffset.UtcNow);

            var updateResult = await controllerA.UpdateNodeAsync(childId.Value, updatedPayload, CancellationToken.None);
            var okUpdated = Assert.IsType<OkObjectResult>(updateResult.Result);
            var updatedNode = Assert.IsType<MindMapNode>(okUpdated.Value);
            Assert.Equal("Epsilon-Delta Proofs", updatedNode.ConceptTitle);
            Assert.Equal(MasteryStatus.Solid, updatedNode.MasteryStatus);

            var selfParentPayload = new MindMapNode(
                MindMapNodeId.New(),
                studentA,
                "BIS0003-15",
                "Invalid Self Parent",
                parentNodeId: childId,
                MasteryStatus.InProgress,
                "",
                DateTimeOffset.UtcNow);
            var badRequestResult = await controllerA.UpdateNodeAsync(childId.Value, selfParentPayload, CancellationToken.None);
            Assert.IsType<BadRequestObjectResult>(badRequestResult.Result);
        }

        // Verify RLS isolation for student B
        await using (var dbContextB = CreateDbContext(studentB))
        {
            var controllerB = new MindMapController(new MindMapRepository(dbContextB));

            var listB = await controllerB.ListNodesAsync(courseCode: null, CancellationToken.None);
            var okB = Assert.IsType<OkObjectResult>(listB.Result);
            var nodesB = Assert.IsAssignableFrom<IReadOnlyList<MindMapNode>>(okB.Value);
            Assert.Empty(nodesB);

            var deleteB = await controllerB.DeleteNodeAsync(childId.Value, CancellationToken.None);
            Assert.IsType<NotFoundResult>(deleteB);
        }

        // Delete by owner
        await using (var dbContextA = CreateDbContext(studentA))
        {
            var controllerA = new MindMapController(new MindMapRepository(dbContextA));

            var deleteChild = await controllerA.DeleteNodeAsync(childId.Value, CancellationToken.None);
            Assert.IsType<NoContentResult>(deleteChild);

            var deleteMissing = await controllerA.DeleteNodeAsync(childId.Value, CancellationToken.None);
            Assert.IsType<NotFoundResult>(deleteMissing);
        }
    }

    [Fact]
    public async Task ExamReviewController_ShouldPerformCrudCompleteAndEnforceRls()
    {
        var studentA = StudentId.New();
        var studentB = StudentId.New();
        var sessionId = ExamReviewSessionId.New();

        await using (var dbContextA = CreateDbContext(studentA))
        {
            var controllerA = new ExamReviewController(new ExamReviewRepository(dbContextA));

            var session = new ExamReviewSession(
                sessionId,
                studentA,
                "BCN0402-15",
                "P1 Derivatives Review",
                DateTimeOffset.UtcNow.AddDays(5),
                "[\"Chain Rule\",\"Implicit Differentiation\"]",
                completed: false,
                DateTimeOffset.UtcNow,
                completedAt: null);

            var createResult = await controllerA.CreateSessionAsync(session, CancellationToken.None);
            var created = Assert.IsType<CreatedResult>(createResult.Result);
            var createdSession = Assert.IsType<ExamReviewSession>(created.Value);
            Assert.Equal(sessionId, createdSession.Id);
            Assert.False(createdSession.Completed);

            var listResult = await controllerA.ListSessionsAsync(courseCode: "BCN0402-15", CancellationToken.None);
            var okList = Assert.IsType<OkObjectResult>(listResult.Result);
            var sessions = Assert.IsAssignableFrom<IReadOnlyList<ExamReviewSession>>(okList.Value);
            Assert.Single(sessions);

            var completeResult = await controllerA.CompleteSessionAsync(sessionId.Value, CancellationToken.None);
            var okComplete = Assert.IsType<OkObjectResult>(completeResult.Result);
            var completedSession = Assert.IsType<ExamReviewSession>(okComplete.Value);
            Assert.True(completedSession.Completed);
            Assert.NotNull(completedSession.CompletedAt);
        }

        // Verify RLS isolation for student B
        await using (var dbContextB = CreateDbContext(studentB))
        {
            var controllerB = new ExamReviewController(new ExamReviewRepository(dbContextB));

            var listB = await controllerB.ListSessionsAsync(courseCode: null, CancellationToken.None);
            var okB = Assert.IsType<OkObjectResult>(listB.Result);
            var sessionsB = Assert.IsAssignableFrom<IReadOnlyList<ExamReviewSession>>(okB.Value);
            Assert.Empty(sessionsB);

            var completeB = await controllerB.CompleteSessionAsync(sessionId.Value, CancellationToken.None);
            Assert.IsType<NotFoundResult>(completeB.Result);

            var deleteB = await controllerB.DeleteSessionAsync(sessionId.Value, CancellationToken.None);
            Assert.IsType<NotFoundResult>(deleteB);
        }

        // Delete by owner
        await using (var dbContextA = CreateDbContext(studentA))
        {
            var controllerA = new ExamReviewController(new ExamReviewRepository(dbContextA));

            var deleteResult = await controllerA.DeleteSessionAsync(sessionId.Value, CancellationToken.None);
            Assert.IsType<NoContentResult>(deleteResult);

            var deleteAgain = await controllerA.DeleteSessionAsync(sessionId.Value, CancellationToken.None);
            Assert.IsType<NotFoundResult>(deleteAgain);
        }
    }
}
