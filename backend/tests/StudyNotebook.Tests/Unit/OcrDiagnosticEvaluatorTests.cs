using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using PublicaPlus.StudyNotebook.Service.Semantic.OcrDiagnostic;
using PublicaPlus.StudyNotebook.Service.Semantic.OcrDiagnostic.Models;
using Xunit;

namespace PublicaPlus.StudyNotebook.Tests.Unit;

public sealed class OcrDiagnosticEvaluatorTests
{
    [Theory]
    [InlineData("data:image/jpeg;base64,/9j/4AAQ=", "/9j/4AAQ=", "image/jpeg")]
    [InlineData("  data:image/webp;base64,UklGRg==  ", "UklGRg==", "image/webp")]
    [InlineData("data:image/png;base64,iVBORw0KGgo=", "iVBORw0KGgo=", "image/png")]
    public void ParseBase64Image_ShouldExtractMimeTypeAndPayload_FromDataUri(
        string raw,
        string expectedBase64,
        string expectedMimeType)
    {
        var (imageBase64, mimeType) = OcrDiagnosticEvaluator.ParseBase64Image(raw);

        Assert.Equal(expectedBase64, imageBase64);
        Assert.Equal(expectedMimeType, mimeType);
    }

    [Theory]
    [InlineData("iVBORw0KGgo=", "iVBORw0KGgo=", "image/png")]
    [InlineData("  /9j/4AAQSkZJRg==  ", "/9j/4AAQSkZJRg==", "image/png")]
    [InlineData("data:;base64,iVBORw0KGgo=", "iVBORw0KGgo=", "image/png")]
    public void ParseBase64Image_ShouldDefaultToImagePng_ForRawBase64OrEmptyMime(
        string raw,
        string expectedBase64,
        string expectedMimeType)
    {
        var (imageBase64, mimeType) = OcrDiagnosticEvaluator.ParseBase64Image(raw);

        Assert.Equal(expectedBase64, imageBase64);
        Assert.Equal(expectedMimeType, mimeType);
    }

    [Fact]
    public async Task EvaluateAsync_ShouldCallAiOrchestrationAndMapCorrectResponse()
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
                    extractedText = "integral(x^2) = x^3/3 | 0..3 = 9",
                    isCorrect = true,
                    diagnosticSummary = "Todos os passos da integral definida estão corretos.",
                    detectedErrors = Array.Empty<string>(),
                    suggestedNextStep = "Experimente resolver com limites negativos.",
                    provider = "gemini"
                })
            };
        });

        using var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri("http://ai-orchestration.local/")
        };
        var evaluator = new OcrDiagnosticEvaluator(httpClient);
        var input = new OcrDiagnosticInput(
            "BCM0504",
            "Integrais Definidas",
            "Calcule a integral de x^2 de 0 a 3.",
            "encontrar primitiva; aplicar limites",
            "x^3/3 de 0 a 3 = 9",
            "data:image/jpeg;base64,/9j/4AAQ=");

        var result = await evaluator.EvaluateAsync(input, authorizationHeader: "Bearer ocr-token");

        Assert.NotNull(capturedRequest);
        Assert.Equal(HttpMethod.Post, capturedRequest.Method);
        Assert.Equal("http://ai-orchestration.local/api/v1/ai/ocr/diagnostics", capturedRequest.RequestUri?.ToString());
        Assert.True(capturedRequest.Headers.TryGetValues("Authorization", out var authValues));
        Assert.Equal("Bearer ocr-token", Assert.Single(authValues));

        Assert.NotNull(capturedBody);
        using var bodyDoc = JsonDocument.Parse(capturedBody);
        Assert.Equal("/9j/4AAQ=", bodyDoc.RootElement.GetProperty("imageBase64").GetString());
        Assert.Equal("image/jpeg", bodyDoc.RootElement.GetProperty("mimeType").GetString());
        Assert.Contains("BCM0504", bodyDoc.RootElement.GetProperty("exerciseContext").GetString());
        Assert.Equal("encontrar primitiva; aplicar limites", bodyDoc.RootElement.GetProperty("expectedAnswer").GetString());

        Assert.Equal("MASTERED", result.MasteryStatus);
        Assert.Contains("Todos os passos da integral definida estão corretos.", result.Strengths);
        Assert.Contains("Nenhuma lacuna conceitual crítica", result.ConceptualGap);
        Assert.Equal("Experimente resolver com limites negativos.", result.NextHint);
        Assert.Contains("Pontos fortes:", result.FormattedFeedback);
    }

    [Fact]
    public async Task EvaluateAsync_ShouldMapPartialStatusAndDetectedErrors_WhenIsCorrectIsFalse()
    {
        var handler = new StubHttpMessageHandler((_, _) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new
                {
                    extractedText = "d/dx sen(3x^2) = cos(3x^2)",
                    isCorrect = false,
                    diagnosticSummary = "Derivada externa aplicada corretamente.",
                    detectedErrors = new[] { "Faltou multiplicar pela derivada interna 6x" },
                    suggestedNextStep = "Aplique a regra da cadeia multiplicando por 6x.",
                    provider = "gemini"
                })
            }));

        using var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri("http://ai-orchestration.local/")
        };
        var evaluator = new OcrDiagnosticEvaluator(httpClient);
        var input = new OcrDiagnosticInput(
            "BCM0504",
            "Regra da Cadeia",
            "Derive sen(3x^2).",
            "derivada externa; derivada interna",
            null,
            "iVBORw0KGgo=");

        var result = await evaluator.EvaluateAsync(input);

        Assert.Equal("PARTIAL", result.MasteryStatus);
        Assert.Equal("Faltou multiplicar pela derivada interna 6x", result.ConceptualGap);
        Assert.Equal("Aplique a regra da cadeia multiplicando por 6x.", result.NextHint);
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
        var evaluator = new OcrDiagnosticEvaluator(httpClient);
        var input = new OcrDiagnosticInput(
            "BCM0504",
            "Limites",
            "Calcule lim x->0 sen(x)/x.",
            string.Empty,
            null,
            "data:image/png;base64,iVBORw0KGgo=");

        var expectedLocal = evaluator.Evaluate(input);
        var actual = await evaluator.EvaluateAsync(input, "Bearer token");

        Assert.Equal(expectedLocal.MasteryStatus, actual.MasteryStatus);
        Assert.Equal(expectedLocal.ConceptualGap, actual.ConceptualGap);
        Assert.Equal(expectedLocal.NextHint, actual.NextHint);
    }

    [Fact]
    public async Task EvaluateAsync_ShouldFallbackToLocalEvaluator_WhenNetworkErrorOccurs()
    {
        var handler = new StubHttpMessageHandler((_, _) =>
            throw new HttpRequestException("Service unreachable"));

        using var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri("http://ai-orchestration.local/")
        };
        var evaluator = new OcrDiagnosticEvaluator(httpClient);
        var input = new OcrDiagnosticInput(
            "BCJ0204",
            "Leis de Newton",
            "Calcule a força resultante.",
            string.Empty,
            "F = m * a",
            "iVBORw0KGgo=");

        var expectedLocal = evaluator.Evaluate(input);
        var actual = await evaluator.EvaluateAsync(input);

        Assert.Equal(expectedLocal.MasteryStatus, actual.MasteryStatus);
        Assert.Equal(expectedLocal.ConceptualGap, actual.ConceptualGap);
        Assert.Equal(expectedLocal.NextHint, actual.NextHint);
    }

    [Fact]
    public async Task EvaluateAsync_ShouldUseLocalEvaluatorWithoutHttpCall_WhenNoImageProvided()
    {
        var called = false;
        var handler = new StubHttpMessageHandler((_, _) =>
        {
            called = true;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK));
        });

        using var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri("http://ai-orchestration.local/")
        };
        var evaluator = new OcrDiagnosticEvaluator(httpClient);
        var input = new OcrDiagnosticInput(
            "BCJ0204",
            "Segunda Lei de Newton",
            "Calcule a aceleração.",
            string.Empty,
            "a = 5 m/s^2",
            OcrImageBase64: null);

        var expectedLocal = evaluator.Evaluate(input);
        var actual = await evaluator.EvaluateAsync(input);

        Assert.False(called);
        Assert.Equal(expectedLocal.MasteryStatus, actual.MasteryStatus);
        Assert.Equal(expectedLocal.ConceptualGap, actual.ConceptualGap);
    }

    private sealed class StubHttpMessageHandler(
        Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> responder) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken) => responder(request, cancellationToken);
    }
}
