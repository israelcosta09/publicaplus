using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PublicaPlus.ActiveValidation.Service.Application.Controllers;
using PublicaPlus.ActiveValidation.Service.Domain.Feynman;
using PublicaPlus.ActiveValidation.Service.Semantic.FeynmanEvaluation;
using PublicaPlus.ActiveValidation.Service.Syntactic.Persistence;
using PublicaPlus.SharedKernel.Domain.Identity;
using Xunit;

namespace PublicaPlus.ActiveValidation.Tests.Integration;

public sealed class FeynmanSessionsControllerTests
{
    [Fact]
    public async Task CreateAndGetById_ShouldPersistAndReturnSession()
    {
        await using var dbContext = CreateDbContext();
        var controller = CreateController(dbContext, new FeynmanEvaluator());
        var session = CreateSession("BCM0504", "Teorema Fundamental do Cálculo");

        var createAction = await controller.CreateAsync(session, CancellationToken.None);
        var created = Assert.IsType<CreatedResult>(createAction.Result);
        Assert.Equal($"/api/v1/feynman/sessions/{session.Id.Value}", created.Location);
        var createdSession = Assert.IsType<FeynmanSession>(created.Value);
        Assert.Equal(session.Id, createdSession.Id);

        var getAction = await controller.GetByIdAsync(session.Id.Value, CancellationToken.None);
        var ok = Assert.IsType<OkObjectResult>(getAction.Result);
        var fetched = Assert.IsType<FeynmanSession>(ok.Value);
        Assert.Equal(session.Id, fetched.Id);
        Assert.Equal("BCM0504", fetched.CourseCode);
    }

    [Fact]
    public async Task GetById_ShouldReturnNotFound_WhenSessionDoesNotExist()
    {
        await using var dbContext = CreateDbContext();
        var controller = CreateController(dbContext, new FeynmanEvaluator());

        var action = await controller.GetByIdAsync(Guid.NewGuid(), CancellationToken.None);

        Assert.IsType<NotFoundResult>(action.Result);
    }

    [Fact]
    public async Task List_ShouldReturnAllSessionsAndFilterByCourseCode()
    {
        await using var dbContext = CreateDbContext();
        var controller = CreateController(dbContext, new FeynmanEvaluator());

        var session1 = CreateSession("BCM0504", "Derivadas");
        var session2 = CreateSession("BCJ0204", "Leis de Newton");
        await controller.CreateAsync(session1, CancellationToken.None);
        await controller.CreateAsync(session2, CancellationToken.None);

        var allAction = await controller.ListAsync(null, null, CancellationToken.None);
        var allOk = Assert.IsType<OkObjectResult>(allAction.Result);
        var allSessions = Assert.IsAssignableFrom<IReadOnlyList<FeynmanSession>>(allOk.Value);
        Assert.Equal(2, allSessions.Count);

        var filteredAction = await controller.ListAsync("bcm0504", null, CancellationToken.None);
        var filteredOk = Assert.IsType<OkObjectResult>(filteredAction.Result);
        var filteredSessions = Assert.IsAssignableFrom<IReadOnlyList<FeynmanSession>>(filteredOk.Value);
        var single = Assert.Single(filteredSessions);
        Assert.Equal("BCM0504", single.CourseCode);
    }

    [Fact]
    public async Task Evaluate_ShouldForwardAuthorizationHeaderUpdateSessionAndReturnOk()
    {
        await using var dbContext = CreateDbContext();
        string? capturedAuth = null;

        var handler = new StubHttpMessageHandler((request, _) =>
        {
            if (request.Headers.TryGetValues("Authorization", out var values))
            {
                capturedAuth = values.FirstOrDefault();
            }

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new
                {
                    score = 91,
                    summary = "Domínio excelente do conceito.",
                    strengths = new[] { "Clareza", "Analogia precisa" },
                    gaps = Array.Empty<string>(),
                    nextPrompt = "Como isso se generaliza para múltiplas dimensões?",
                    provider = "gemini"
                })
            });
        });

        using var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri("http://ai-orchestration.local/")
        };

        var httpContext = new DefaultHttpContext();
        httpContext.Request.Headers.Authorization = "Bearer feynman-token";
        var httpContextAccessor = new HttpContextAccessor { HttpContext = httpContext };

        var controller = CreateController(
            dbContext,
            new FeynmanEvaluator(httpClient, httpContextAccessor),
            "Bearer feynman-token");
        var session = CreateSession("BCM0504", "Regra da Cadeia");
        await controller.CreateAsync(session, CancellationToken.None);

        var submission = new FeynmanEvaluationSubmission(
            "A regra da cadeia permite derivar funções compostas multiplicando a derivada externa pela interna.");

        var action = await controller.EvaluateAsync(session.Id.Value, submission, CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(action.Result);
        var updated = Assert.IsType<FeynmanSession>(ok.Value);
        Assert.Equal("Bearer feynman-token", capturedAuth);
        Assert.Equal(91, updated.ClarityScore);
        Assert.Equal(MasteryLevel.Mastered, updated.MasteryLevel);
        Assert.Equal(submission.StudentExplanation, updated.StudentExplanation);
        Assert.Contains("Domínio excelente do conceito.", updated.FeedbackSummary);
        Assert.Equal("Como isso se generaliza para múltiplas dimensões?", updated.GuidingQuestion);
    }

    [Fact]
    public async Task Evaluate_ShouldCapMasteredToDeveloping_WhenWithConsultationIsTrue()
    {
        await using var dbContext = CreateDbContext();
        var handler = new StubHttpMessageHandler((_, _) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new
                {
                    score = 94,
                    summary = "Explicação clara e completa.",
                    strengths = new[] { "Clareza" },
                    gaps = Array.Empty<string>(),
                    nextPrompt = "Tente explicar sem consultar suas notas.",
                    provider = "gemini"
                })
            }));

        using var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri("http://ai-orchestration.local/")
        };

        var controller = CreateController(dbContext, new FeynmanEvaluator(httpClient));
        var session = CreateSession("BCM0504", "Teorema de Stokes");
        await controller.CreateAsync(session, CancellationToken.None);

        var submission = new FeynmanEvaluationSubmission(
            "O teorema de Stokes relaciona a integral de superfície do rotacional com a integral de linha na fronteira.",
            withConsultation: true);

        var action = await controller.EvaluateAsync(session.Id.Value, submission, CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(action.Result);
        var updated = Assert.IsType<FeynmanSession>(ok.Value);
        Assert.Equal(MasteryLevel.Developing, updated.MasteryLevel);
        Assert.Contains(
            " (Avaliado em Modo Com Consulta: teto de proficiência limitado a Em Evolução.)",
            updated.FeedbackSummary);
    }

    [Fact]
    public async Task Evaluate_ShouldAllowMastered_WhenWithConsultationIsFalse()
    {
        await using var dbContext = CreateDbContext();
        var handler = new StubHttpMessageHandler((_, _) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new
                {
                    score = 94,
                    summary = "Explicação clara e completa.",
                    strengths = new[] { "Clareza" },
                    gaps = Array.Empty<string>(),
                    nextPrompt = "Como aplicar em superfícies fechadas?",
                    provider = "gemini"
                })
            }));

        using var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri("http://ai-orchestration.local/")
        };

        var controller = CreateController(dbContext, new FeynmanEvaluator(httpClient));
        var session = CreateSession("BCM0504", "Teorema de Stokes");
        await controller.CreateAsync(session, CancellationToken.None);

        var submission = new FeynmanEvaluationSubmission(
            "O teorema de Stokes relaciona a integral de superfície do rotacional com a integral de linha na fronteira.",
            withConsultation: false);

        var action = await controller.EvaluateAsync(session.Id.Value, submission, CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(action.Result);
        var updated = Assert.IsType<FeynmanSession>(ok.Value);
        Assert.Equal(MasteryLevel.Mastered, updated.MasteryLevel);
        Assert.DoesNotContain("Modo Com Consulta", updated.FeedbackSummary);
    }

    [Fact]
    public async Task Evaluate_ShouldReturnNotFound_WhenSessionDoesNotExist()
    {
        await using var dbContext = CreateDbContext();
        var controller = CreateController(dbContext, new FeynmanEvaluator());
        var submission = new FeynmanEvaluationSubmission("Explicação com tamanho suficiente para validação.");

        var action = await controller.EvaluateAsync(Guid.NewGuid(), submission, CancellationToken.None);

        Assert.IsType<NotFoundResult>(action.Result);
    }

    [Fact]
    public async Task Delete_ShouldRemoveSessionAndReturnNoContent()
    {
        await using var dbContext = CreateDbContext();
        var controller = CreateController(dbContext, new FeynmanEvaluator());
        var session = CreateSession("BCM0504", "Integrais");
        await controller.CreateAsync(session, CancellationToken.None);

        var deleteAction = await controller.DeleteAsync(session.Id.Value, CancellationToken.None);
        Assert.IsType<NoContentResult>(deleteAction);

        var getAction = await controller.GetByIdAsync(session.Id.Value, CancellationToken.None);
        Assert.IsType<NotFoundResult>(getAction.Result);
    }

    [Fact]
    public async Task Delete_ShouldReturnNotFound_WhenSessionDoesNotExist()
    {
        await using var dbContext = CreateDbContext();
        var controller = CreateController(dbContext, new FeynmanEvaluator());

        var action = await controller.DeleteAsync(Guid.NewGuid(), CancellationToken.None);

        Assert.IsType<NotFoundResult>(action);
    }

    private static ActiveValidationDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<ActiveValidationDbContext>()
            .UseInMemoryDatabase($"active-validation-tests-{Guid.NewGuid()}")
            .Options;

        return new ActiveValidationDbContext(options);
    }

    private static FeynmanSessionsController CreateController(
        ActiveValidationDbContext dbContext,
        FeynmanEvaluator evaluator,
        string? authorizationHeader = null)
    {
        var repository = new FeynmanSessionRepository(dbContext);
        var httpContext = new DefaultHttpContext();
        if (!string.IsNullOrWhiteSpace(authorizationHeader))
        {
            httpContext.Request.Headers.Authorization = authorizationHeader;
        }

        return new FeynmanSessionsController(repository, evaluator)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = httpContext
            }
        };
    }

    private static FeynmanSession CreateSession(string courseCode, string conceptTitle) =>
        new(
            FeynmanSessionId.New(),
            StudentId.New(),
            courseCode,
            conceptTitle,
            studentExplanation: null,
            clarityScore: 0,
            masteryLevel: MasteryLevel.NeedsReview,
            feedbackSummary: null,
            guidingQuestion: null,
            createdAt: DateTimeOffset.UtcNow,
            updatedAt: DateTimeOffset.UtcNow);

    private sealed class StubHttpMessageHandler(
        Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> responder) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken) => responder(request, cancellationToken);
    }
}
