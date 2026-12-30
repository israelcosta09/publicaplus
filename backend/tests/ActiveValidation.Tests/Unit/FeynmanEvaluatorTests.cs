using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using PublicaPlus.ActiveValidation.Service.Semantic.FeynmanEvaluation;
using Xunit;

namespace PublicaPlus.ActiveValidation.Tests.Unit;

public sealed class FeynmanEvaluatorTests
{
    [Fact]
    public async Task EvaluateAsync_ShouldCallAiOrchestrationAndMapResponse_WhenServiceReturnsSuccess()
    {
        HttpRequestMessage? capturedRequest = null;
        string? capturedBody = null;

        var handler = new StubHttpMessageHandler(async (request, ct) =>
        {
            capturedRequest = request;
            capturedBody = await request.Content!.ReadAsStringAsync(ct);

            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new
                {
                    score = 88,
                    summary = "Explicação clara e bem estruturada.",
                    strengths = new[] { "Uso de analogia eficaz", "Boa progressão lógica" },
                    gaps = new[] { "Explorar caso-limite" },
                    nextPrompt = "O que acontece quando o caso base não é atingido?",
                    provider = "gemini"
                })
            };
        });

        using var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri("http://ai-orchestration.local/")
        };
        var evaluator = new FeynmanEvaluator(httpClient);

        var result = await evaluator.EvaluateAsync(
            "Recursão",
            "Recursão é quando uma função chama a si mesma até o caso base.",
            authorizationHeader: "Bearer jwt-token-123");

        Assert.NotNull(capturedRequest);
        Assert.Equal(HttpMethod.Post, capturedRequest.Method);
        Assert.Equal("http://ai-orchestration.local/api/v1/ai/feynman/evaluations", capturedRequest.RequestUri?.ToString());
        Assert.True(capturedRequest.Headers.TryGetValues("Authorization", out var authValues));
        Assert.Equal("Bearer jwt-token-123", Assert.Single(authValues));

        Assert.NotNull(capturedBody);
        using var bodyDoc = JsonDocument.Parse(capturedBody);
        Assert.Equal("Recursão", bodyDoc.RootElement.GetProperty("conceptTitle").GetString());
        Assert.Equal(
            "Recursão é quando uma função chama a si mesma até o caso base.",
            bodyDoc.RootElement.GetProperty("studentExplanation").GetString());

        Assert.Equal(88, result.ClarityScore);
        Assert.Equal("MASTERED", result.MasteryLevel);
        Assert.Contains("Explicação clara e bem estruturada.", result.FeedbackSummary);
        Assert.Contains("Pontos fortes: Uso de analogia eficaz; Boa progressão lógica.", result.FeedbackSummary);
        Assert.Contains("Lacunas a refinar: Explorar caso-limite.", result.FeedbackSummary);
        Assert.Equal("O que acontece quando o caso base não é atingido?", result.GuidingQuestion);
    }

    [Fact]
    public async Task EvaluateAsync_ShouldNotSendAuthorizationHeader_WhenOmittedOrWhitespace()
    {
        HttpRequestMessage? capturedRequest = null;

        var handler = new StubHttpMessageHandler((request, _) =>
        {
            capturedRequest = request;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new
                {
                    score = 70,
                    summary = "Bom progresso.",
                    strengths = Array.Empty<string>(),
                    gaps = Array.Empty<string>(),
                    nextPrompt = "Pode dar um exemplo?",
                    provider = "gemini"
                })
            });
        });

        using var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri("http://ai-orchestration.local/")
        };
        var evaluator = new FeynmanEvaluator(httpClient);

        var result = await evaluator.EvaluateAsync(
            "Derivadas",
            "A derivada mede a taxa de variação instantânea de uma função.",
            authorizationHeader: "   ");

        Assert.NotNull(capturedRequest);
        Assert.False(capturedRequest.Headers.Contains("Authorization"));
        Assert.Equal(70, result.ClarityScore);
        Assert.Equal("DEVELOPING", result.MasteryLevel);
    }

    [Theory]
    [InlineData(150, 100, "MASTERED")]
    [InlineData(-20, 0, "NEEDS_REVIEW")]
    public async Task EvaluateAsync_ShouldClampScoreToValidRange(int rawScore, int expectedScore, string expectedMastery)
    {
        var handler = new StubHttpMessageHandler((_, _) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new
                {
                    score = rawScore,
                    summary = "Resumo.",
                    strengths = Array.Empty<string>(),
                    gaps = Array.Empty<string>(),
                    nextPrompt = "Próxima pergunta?",
                    provider = "gemini"
                })
            }));

        using var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri("http://ai-orchestration.local/")
        };
        var evaluator = new FeynmanEvaluator(httpClient);

        var result = await evaluator.EvaluateAsync("Limites", "Explicação de teste para clamp de score.");

        Assert.Equal(expectedScore, result.ClarityScore);
        Assert.Equal(expectedMastery, result.MasteryLevel);
    }

    [Fact]
    public async Task EvaluateAsync_ShouldFallbackToLocalEvaluator_WhenServiceReturns500()
    {
        var handler = new StubHttpMessageHandler((_, _) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.InternalServerError)));

        using var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri("http://ai-orchestration.local/")
        };
        var evaluator = new FeynmanEvaluator(httpClient);

        const string concept = "Recursão em Algoritmos";
        const string explanation = "É quando uma função chama ela mesma.";

        var expectedLocal = evaluator.Evaluate(concept, explanation);
        var actual = await evaluator.EvaluateAsync(concept, explanation, "Bearer token");

        Assert.Equal(expectedLocal, actual);
    }

    [Fact]
    public async Task EvaluateAsync_ShouldFallbackToLocalEvaluator_WhenNetworkErrorOccurs()
    {
        var handler = new StubHttpMessageHandler((_, _) =>
            throw new HttpRequestException("Connection refused"));

        using var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri("http://ai-orchestration.local/")
        };
        var evaluator = new FeynmanEvaluator(httpClient);

        const string concept = "Segunda Lei de Newton";
        const string explanation = "Força resultante é igual à massa vezes a aceleração.";

        var expectedLocal = evaluator.Evaluate(concept, explanation);
        var actual = await evaluator.EvaluateAsync(concept, explanation, "Bearer token");

        Assert.Equal(expectedLocal, actual);
    }

    [Fact]
    public async Task EvaluateAsync_ShouldFallbackToLocalEvaluator_WhenHttpClientHasNoBaseAddress()
    {
        var called = false;
        var handler = new StubHttpMessageHandler((_, _) =>
        {
            called = true;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK));
        });

        using var httpClient = new HttpClient(handler);
        var evaluator = new FeynmanEvaluator(httpClient);

        const string concept = "Integrais";
        const string explanation = "A integral calcula a área sob a curva.";

        var expectedLocal = evaluator.Evaluate(concept, explanation);
        var actual = await evaluator.EvaluateAsync(concept, explanation);

        Assert.False(called);
        Assert.Equal(expectedLocal, actual);
    }

    private sealed class StubHttpMessageHandler(
        Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> responder) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken) => responder(request, cancellationToken);
    }
}
