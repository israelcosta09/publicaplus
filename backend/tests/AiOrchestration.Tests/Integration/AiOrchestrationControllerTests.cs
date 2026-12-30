using System.Net;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using PublicaPlus.AiOrchestration.Service.Application.Controllers;
using PublicaPlus.AiOrchestration.Service.Semantic.Gemini;
using PublicaPlus.AiOrchestration.Service.Semantic.Orchestration;
using PublicaPlus.AiOrchestration.Service.Semantic.Orchestration.Models;
using Xunit;

namespace PublicaPlus.AiOrchestration.Tests.Integration;

public sealed class AiOrchestrationControllerTests
{
    private sealed class StubHttpMessageHandler(
        Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> handler) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken) => handler(request, cancellationToken);
    }

    private sealed class StubHttpClientFactory(HttpMessageHandler handler) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new(handler, disposeHandler: false);
    }

    private static AiOrchestrationController CreateController(
        StubHttpMessageHandler? handler = null,
        string? apiKey = null)
    {
        var settings = new Dictionary<string, string?>();
        if (apiKey is not null)
        {
            settings["Ai:ApiKey"] = apiKey;
        }

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(settings)
            .Build();

        var effectiveHandler = handler ?? new StubHttpMessageHandler((_, _) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)));

        var geminiClient = new GeminiClient(
            new StubHttpClientFactory(effectiveHandler),
            configuration,
            NullLogger<GeminiClient>.Instance);

        var orchestrator = new AiOrchestrator(
            geminiClient,
            new DeterministicFallbackGenerator(),
            NullLogger<AiOrchestrator>.Instance);

        var controller = new AiOrchestrationController(orchestrator)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal(new ClaimsIdentity(
                        [new Claim("sub", Guid.NewGuid().ToString())],
                        "TestAuth"))
                }
            }
        };

        return controller;
    }

    private static HttpResponseMessage BuildGeminiResponse(string candidateText)
    {
        var payload = new
        {
            candidates = new[]
            {
                new
                {
                    content = new
                    {
                        parts = new[] { new { text = candidateText } }
                    }
                }
            }
        };

        return new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json")
        };
    }

    [Theory]
    [InlineData("", "Explicação válida")]
    [InlineData("   ", "Explicação válida")]
    [InlineData("Derivadas", "")]
    [InlineData("Derivadas", "   ")]
    public async Task EvaluateFeynman_ShouldReturnBadRequest_WhenRequiredFieldsAreMissing(
        string conceptTitle,
        string studentExplanation)
    {
        var controller = CreateController();

        var result = await controller.EvaluateFeynman(
            new FeynmanInferenceRequest(conceptTitle, studentExplanation),
            CancellationToken.None);

        var badRequest = Assert.IsType<BadRequestObjectResult>(result.Result);
        Assert.Contains("ConceptTitle", badRequest.Value?.ToString());
    }

    [Fact]
    public async Task EvaluateFeynman_ShouldReturnOkWithGeminiResponse()
    {
        var geminiJson = """
            {
              "score": 92,
              "summary": "Boa explicação sobre limites.",
              "strengths": ["Definição clara"],
              "gaps": ["Adicionar exemplo gráfico"],
              "nextPrompt": "Qual a diferença entre limite lateral esquerdo e direito?"
            }
            """;

        var handler = new StubHttpMessageHandler((_, _) => Task.FromResult(BuildGeminiResponse(geminiJson)));
        var controller = CreateController(handler, apiKey: "test-key");

        var result = await controller.EvaluateFeynman(
            new FeynmanInferenceRequest("Limites", "O limite descreve o comportamento da função perto de um ponto."),
            CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var payload = Assert.IsType<FeynmanInferenceResponse>(ok.Value);
        Assert.Equal(AiOrchestrator.GeminiProviderName, payload.Provider);
        Assert.Equal(92, payload.Score);
    }

    [Fact]
    public async Task EvaluateFeynman_ShouldReturnOkWithFallback_WhenApiKeyIsMissing()
    {
        var controller = CreateController(apiKey: null);

        var result = await controller.EvaluateFeynman(
            new FeynmanInferenceRequest("Integrais", "A integral calcula a área sob a curva de uma função contínua."),
            CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var payload = Assert.IsType<FeynmanInferenceResponse>(ok.Value);
        Assert.Equal(DeterministicFallbackGenerator.ProviderName, payload.Provider);
        Assert.InRange(payload.Score, 0, 100);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task DiagnoseOcr_ShouldReturnBadRequest_WhenImageBase64IsMissing(string invalidImage)
    {
        var controller = CreateController();

        var result = await controller.DiagnoseOcr(
            new OcrDiagnosticInferenceRequest(invalidImage),
            CancellationToken.None);

        var badRequest = Assert.IsType<BadRequestObjectResult>(result.Result);
        Assert.Contains("ImageBase64", badRequest.Value?.ToString());
    }

    [Fact]
    public async Task DiagnoseOcr_ShouldReturnOkWithDiagnosticResponse()
    {
        var geminiJson = """
            {
              "extractedText": "x^2 = 9 => x = +/-3",
              "isCorrect": true,
              "diagnosticSummary": "Solução correta.",
              "detectedErrors": [],
              "suggestedNextStep": "Praticar equações do segundo grau completas."
            }
            """;

        var handler = new StubHttpMessageHandler((_, _) => Task.FromResult(BuildGeminiResponse(geminiJson)));
        var controller = CreateController(handler, apiKey: "test-key");

        var result = await controller.DiagnoseOcr(
            new OcrDiagnosticInferenceRequest("iVBORw0KGgo=", "image/png", "Equação quadrática"),
            CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var payload = Assert.IsType<OcrDiagnosticInferenceResponse>(ok.Value);
        Assert.Equal(AiOrchestrator.GeminiProviderName, payload.Provider);
        Assert.True(payload.IsCorrect);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task ExtractConcepts_ShouldReturnBadRequest_WhenSourceTextIsMissing(string invalidSource)
    {
        var controller = CreateController();

        var result = await controller.ExtractConcepts(
            new ConceptExtractionInferenceRequest(invalidSource),
            CancellationToken.None);

        var badRequest = Assert.IsType<BadRequestObjectResult>(result.Result);
        Assert.Contains("SourceText", badRequest.Value?.ToString());
    }

    [Fact]
    public async Task ExtractConcepts_ShouldReturnOkWithExtractedConcepts()
    {
        var controller = CreateController(apiKey: null);

        var result = await controller.ExtractConcepts(
            new ConceptExtractionInferenceRequest("1. Espaços Vetoriais\n2. Transformações Lineares", "Álgebra Linear", 5),
            CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var payload = Assert.IsType<ConceptExtractionInferenceResponse>(ok.Value);
        Assert.Equal(2, payload.Concepts.Count);
        Assert.Equal("Espaços Vetoriais", payload.Concepts[0].Title);
    }
}
