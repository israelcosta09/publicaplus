using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using PublicaPlus.AiOrchestration.Service.Semantic.Gemini;
using PublicaPlus.AiOrchestration.Service.Semantic.Orchestration;
using PublicaPlus.AiOrchestration.Service.Semantic.Orchestration.Models;
using Xunit;

namespace PublicaPlus.AiOrchestration.Tests.Unit;

public sealed class AiOrchestratorTests
{
    private sealed class StubHttpMessageHandler(
        Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> handler) : HttpMessageHandler
    {
        public int CallCount { get; private set; }
        public Uri? LastRequestUri { get; private set; }
        public string? LastRequestBody { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            CallCount++;
            LastRequestUri = request.RequestUri;
            LastRequestBody = request.Content is null
                ? null
                : await request.Content.ReadAsStringAsync(cancellationToken);

            return await handler(request, cancellationToken);
        }
    }

    private sealed class StubHttpClientFactory(HttpMessageHandler handler) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new(handler, disposeHandler: false);
    }

    private static AiOrchestrator CreateOrchestrator(
        StubHttpMessageHandler handler,
        string? apiKey = "test-api-key",
        string? model = "gemini-2.5-flash")
    {
        var settings = new Dictionary<string, string?>();
        if (apiKey is not null)
        {
            settings["Ai:ApiKey"] = apiKey;
        }

        if (model is not null)
        {
            settings["Ai:Model"] = model;
        }

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(settings)
            .Build();

        var geminiClient = new GeminiClient(
            new StubHttpClientFactory(handler),
            configuration,
            NullLogger<GeminiClient>.Instance);

        return new AiOrchestrator(
            geminiClient,
            new DeterministicFallbackGenerator(),
            NullLogger<AiOrchestrator>.Instance);
    }

    private static HttpResponseMessage BuildGeminiResponse(string candidateText, HttpStatusCode statusCode = HttpStatusCode.OK)
    {
        var payload = new
        {
            candidates = new[]
            {
                new
                {
                    content = new
                    {
                        parts = new[]
                        {
                            new { text = candidateText }
                        }
                    }
                }
            }
        };

        return new HttpResponseMessage(statusCode)
        {
            Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json")
        };
    }

    // -------------------------------------------------------------------------
    // DeterministicFallbackGenerator tests
    // -------------------------------------------------------------------------

    [Theory]
    [InlineData(5, 40)]
    [InlineData(15, 65)]
    [InlineData(30, 80)]
    [InlineData(65, 88)]
    public void BuildFeynmanFallback_ShouldScaleScoreByWordCount(int wordCount, int expectedScore)
    {
        var generator = new DeterministicFallbackGenerator();
        var explanation = string.Join(' ', Enumerable.Repeat("palavra", wordCount));
        var request = new FeynmanInferenceRequest("Derivadas", explanation);

        var response = generator.BuildFeynmanFallback(request);

        Assert.Equal(expectedScore, response.Score);
        Assert.Equal(DeterministicFallbackGenerator.ProviderName, response.Provider);
        Assert.Contains("Derivadas", response.Summary);
        Assert.NotEmpty(response.Strengths);
        Assert.NotEmpty(response.Gaps);
        Assert.Contains("Derivadas", response.NextPrompt);
    }

    [Fact]
    public void BuildOcrFallback_ShouldDifferentiateBetweenPresentAndMissingImage()
    {
        var generator = new DeterministicFallbackGenerator();

        var withImage = generator.BuildOcrFallback(new OcrDiagnosticInferenceRequest(
            ImageBase64: "iVBORw0KGgo=",
            ExerciseContext: "Integral por partes"));

        var withoutImage = generator.BuildOcrFallback(new OcrDiagnosticInferenceRequest(
            ImageBase64: "   "));

        Assert.Equal(DeterministicFallbackGenerator.ProviderName, withImage.Provider);
        Assert.False(withImage.IsCorrect);
        Assert.Contains("Integral por partes", withImage.DiagnosticSummary);
        Assert.Contains("imagem recebida com sucesso", withImage.ExtractedText);

        Assert.Equal(DeterministicFallbackGenerator.ProviderName, withoutImage.Provider);
        Assert.False(withoutImage.IsCorrect);
        Assert.Contains("Nenhuma imagem válida", withoutImage.ExtractedText);
        Assert.Contains("Imagem ausente ou vazia", withoutImage.DetectedErrors[0]);
    }

    [Fact]
    public void BuildConceptExtractionFallback_ShouldParseDeduplicateAndClampConcepts()
    {
        var generator = new DeterministicFallbackGenerator();
        var sourceText = """
            1. Limites e Continuidade
            * Derivadas Parciais;
            • limites e continuidade
            2) Integrais Múltiplas
            abc
            """;

        var response = generator.BuildConceptExtractionFallback(new ConceptExtractionInferenceRequest(
            SourceText: sourceText,
            SubjectHint: "Cálculo II",
            MaxConcepts: 2));

        Assert.Equal(DeterministicFallbackGenerator.ProviderName, response.Provider);
        Assert.Equal(2, response.Concepts.Count);
        Assert.Equal("Limites e Continuidade", response.Concepts[0].Title);
        Assert.Contains("Cálculo II", response.Concepts[0].Summary);
        Assert.Equal("INTERMEDIATE", response.Concepts[0].Difficulty);
        Assert.Equal("Derivadas Parciais", response.Concepts[1].Title);
    }

    [Fact]
    public void BuildConceptExtractionFallback_ShouldReturnDefaultBeginnerConceptWhenSourceHasNoValidLines()
    {
        var generator = new DeterministicFallbackGenerator();

        var response = generator.BuildConceptExtractionFallback(new ConceptExtractionInferenceRequest(
            SourceText: "a; b; c",
            SubjectHint: "Álgebra Linear"));

        Assert.Equal(DeterministicFallbackGenerator.ProviderName, response.Provider);
        var concept = Assert.Single(response.Concepts);
        Assert.Equal("Fundamentos de Álgebra Linear", concept.Title);
        Assert.Equal("BEGINNER", concept.Difficulty);
    }

    // -------------------------------------------------------------------------
    // AiOrchestrator + GeminiClient HTTP response parsing tests
    // -------------------------------------------------------------------------

    [Fact]
    public async Task EvaluateFeynmanAsync_ShouldParseGeminiJsonAndClampScore()
    {
        var geminiJson = """
            ```json
            {
              "score": 135,
              "summary": "Excelente domínio do conceito.",
              "strengths": ["Clareza na definição", "Bom exemplo"],
              "gaps": ["Faltou mencionar casos limite"],
              "nextPrompt": "Como isso se aplica em funções descontínuas?"
            }
            ```
            """;

        var handler = new StubHttpMessageHandler((_, _) => Task.FromResult(BuildGeminiResponse(geminiJson)));
        var orchestrator = CreateOrchestrator(handler, apiKey: "my-secret-key", model: "gemini-2.5-flash");

        var response = await orchestrator.EvaluateFeynmanAsync(new FeynmanInferenceRequest(
            ConceptTitle: "Teorema Fundamental do Cálculo",
            StudentExplanation: "Relaciona derivação e integração como operações inversas."));

        Assert.Equal(1, handler.CallCount);
        Assert.NotNull(handler.LastRequestUri);
        Assert.Contains("gemini-2.5-flash:generateContent", handler.LastRequestUri!.ToString());
        Assert.Contains("key=my-secret-key", handler.LastRequestUri.ToString());

        Assert.Equal(AiOrchestrator.GeminiProviderName, response.Provider);
        Assert.Equal(100, response.Score);
        Assert.Equal("Excelente domínio do conceito.", response.Summary);
        Assert.Equal(2, response.Strengths.Count);
        Assert.Single(response.Gaps);
        Assert.Equal("Como isso se aplica em funções descontínuas?", response.NextPrompt);
    }

    [Fact]
    public async Task EvaluateFeynmanAsync_ShouldFallbackWhenGeminiReturnsHttpErrorOrInvalidJson()
    {
        var errorHandler = new StubHttpMessageHandler((_, _) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.InternalServerError)));
        var errorOrchestrator = CreateOrchestrator(errorHandler);

        var errorResponse = await errorOrchestrator.EvaluateFeynmanAsync(
            new FeynmanInferenceRequest("Vetores", "Um vetor possui módulo, direção e sentido."));

        Assert.Equal(1, errorHandler.CallCount);
        Assert.Equal(DeterministicFallbackGenerator.ProviderName, errorResponse.Provider);

        var malformedHandler = new StubHttpMessageHandler((_, _) =>
            Task.FromResult(BuildGeminiResponse("{ invalid json")));
        var malformedOrchestrator = CreateOrchestrator(malformedHandler);

        var malformedResponse = await malformedOrchestrator.EvaluateFeynmanAsync(
            new FeynmanInferenceRequest("Vetores", "Um vetor possui módulo, direção e sentido."));

        Assert.Equal(1, malformedHandler.CallCount);
        Assert.Equal(DeterministicFallbackGenerator.ProviderName, malformedResponse.Provider);
    }

    [Fact]
    public async Task DiagnoseOcrAsync_ShouldStripDataUriPrefixAndParseGeminiResponse()
    {
        var geminiJson = """
            {
              "extractedText": "2x + 4 = 10 => x = 3",
              "isCorrect": true,
              "diagnosticSummary": "Resolução correta e bem organizada.",
              "detectedErrors": [],
              "suggestedNextStep": "Avance para equações do segundo grau."
            }
            """;

        var handler = new StubHttpMessageHandler((_, _) => Task.FromResult(BuildGeminiResponse(geminiJson)));
        var orchestrator = CreateOrchestrator(handler);

        var response = await orchestrator.DiagnoseOcrAsync(new OcrDiagnosticInferenceRequest(
            ImageBase64: "data:image/jpeg;base64,QUJDREVGRw==",
            MimeType: "image/jpeg",
            ExerciseContext: "Equação linear",
            ExpectedAnswer: "x = 3"));

        Assert.Equal(1, handler.CallCount);
        Assert.NotNull(handler.LastRequestBody);
        Assert.Contains("QUJDREVGRw==", handler.LastRequestBody);
        Assert.DoesNotContain("data:image/jpeg;base64,", handler.LastRequestBody);
        Assert.Contains("image/jpeg", handler.LastRequestBody);

        Assert.Equal(AiOrchestrator.GeminiProviderName, response.Provider);
        Assert.True(response.IsCorrect);
        Assert.Equal("2x + 4 = 10 => x = 3", response.ExtractedText);
        Assert.Equal("Resolução correta e bem organizada.", response.DiagnosticSummary);
        Assert.Empty(response.DetectedErrors);
    }

    [Fact]
    public async Task DiagnoseOcrAsync_ShouldFallbackImmediatelyWhenImageIsEmpty()
    {
        var handler = new StubHttpMessageHandler((_, _) =>
            throw new InvalidOperationException("HTTP should not be called when image is empty."));
        var orchestrator = CreateOrchestrator(handler);

        var response = await orchestrator.DiagnoseOcrAsync(new OcrDiagnosticInferenceRequest(ImageBase64: "   "));

        Assert.Equal(0, handler.CallCount);
        Assert.Equal(DeterministicFallbackGenerator.ProviderName, response.Provider);
        Assert.False(response.IsCorrect);
    }

    [Fact]
    public async Task ExtractConceptsAsync_ShouldNormalizeConceptsAndRespectMaxConcepts()
    {
        var geminiJson = """
            {
              "concepts": [
                {
                  "title": "Autovalores",
                  "summary": "",
                  "difficulty": " advanced ",
                  "prerequisites": ["Matrizes"]
                },
                {
                  "title": "   ",
                  "summary": "Deve ser ignorado",
                  "difficulty": "BEGINNER",
                  "prerequisites": []
                },
                {
                  "title": "Autovetores",
                  "summary": "Vetores não nulos invariantes sob transformação linear.",
                  "difficulty": "",
                  "prerequisites": ["Autovalores"]
                },
                {
                  "title": "Diagonalização",
                  "summary": "Excede o limite maxConcepts.",
                  "difficulty": "ADVANCED",
                  "prerequisites": []
                }
              ]
            }
            """;

        var handler = new StubHttpMessageHandler((_, _) => Task.FromResult(BuildGeminiResponse(geminiJson)));
        var orchestrator = CreateOrchestrator(handler);

        var response = await orchestrator.ExtractConceptsAsync(new ConceptExtractionInferenceRequest(
            SourceText: "Conteúdo de Álgebra Linear sobre autovalores e autovetores.",
            SubjectHint: "Álgebra Linear",
            MaxConcepts: 2));

        Assert.Equal(1, handler.CallCount);
        Assert.Equal(AiOrchestrator.GeminiProviderName, response.Provider);
        Assert.Equal(2, response.Concepts.Count);

        Assert.Equal("Autovalores", response.Concepts[0].Title);
        Assert.Equal("Autovalores", response.Concepts[0].Summary);
        Assert.Equal("ADVANCED", response.Concepts[0].Difficulty);
        Assert.Single(response.Concepts[0].Prerequisites, "Matrizes");

        Assert.Equal("Autovetores", response.Concepts[1].Title);
        Assert.Equal("INTERMEDIATE", response.Concepts[1].Difficulty);
    }

    [Fact]
    public async Task ExtractConceptsAsync_ShouldFallbackWhenGeminiReturnsEmptyConceptsList()
    {
        var handler = new StubHttpMessageHandler((_, _) =>
            Task.FromResult(BuildGeminiResponse("""{ "concepts": [] }""")));
        var orchestrator = CreateOrchestrator(handler);

        var response = await orchestrator.ExtractConceptsAsync(new ConceptExtractionInferenceRequest(
            SourceText: "Estruturas de Dados\nÁrvores Balanceadas",
            SubjectHint: "AED II"));

        Assert.Equal(1, handler.CallCount);
        Assert.Equal(DeterministicFallbackGenerator.ProviderName, response.Provider);
        Assert.Equal(2, response.Concepts.Count);
    }
}
