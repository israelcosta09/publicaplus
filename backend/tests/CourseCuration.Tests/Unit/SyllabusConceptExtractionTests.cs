using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using PublicaPlus.CourseCuration.Service.Domain.Courses;
using PublicaPlus.CourseCuration.Service.Semantic.ConceptExtraction;
using PublicaPlus.CourseCuration.Service.Semantic.ConceptExtraction.Models;
using Xunit;

namespace PublicaPlus.CourseCuration.Tests.Unit;

public sealed class SyllabusConceptExtractionTests
{
    [Fact]
    public void DeterministicConceptExtractor_StripsMarkersDeduplicatesAndOrdersConcepts()
    {
        var extractor = new DeterministicConceptExtractor();
        var syllabus = """
            Unidade 1: Limites e Continuidade.
            1.2) Derivadas   Parciais;
            - Derivadas Parciais
            * Integrais Multiplas,
            OK
            Módulo 4 - Teorema de Green
            """;

        var concepts = extractor.Extract(syllabus, "Calculo");

        Assert.Equal(4, concepts.Count);
        Assert.Equal("Limites e Continuidade", concepts[0].Title);
        Assert.Equal(0, concepts[0].OrderIndex);
        Assert.Equal("Derivadas Parciais", concepts[1].Title);
        Assert.Equal(1, concepts[1].OrderIndex);
        Assert.Equal("Integrais Multiplas", concepts[2].Title);
        Assert.Equal(2, concepts[2].OrderIndex);
        Assert.Equal("Teorema de Green", concepts[3].Title);
        Assert.Equal(3, concepts[3].OrderIndex);
    }

    [Fact]
    public void DeterministicConceptExtractor_CapsAtMaxConcepts()
    {
        var extractor = new DeterministicConceptExtractor();
        var lines = Enumerable.Range(1, 30).Select(i => $"Tema {i}: Conceito Academico {i}");
        var syllabus = string.Join(Environment.NewLine, lines);

        var concepts = extractor.Extract(syllabus, "Algoritmos");

        Assert.Equal(DeterministicConceptExtractor.MaxConcepts, concepts.Count);
        Assert.Equal(0, concepts[0].OrderIndex);
        Assert.Equal(DeterministicConceptExtractor.MaxConcepts - 1, concepts[^1].OrderIndex);
    }

    [Fact]
    public void DeterministicConceptExtractor_FallsBackToDefaultConceptsWhenSyllabusIsEmpty()
    {
        var extractor = new DeterministicConceptExtractor();

        var withCourseName = extractor.Extract("   ", "Algebra Linear");
        Assert.Equal(3, withCourseName.Count);
        Assert.Equal("Fundamentos de Algebra Linear", withCourseName[0].Title);
        Assert.Equal("Métodos Centrais de Algebra Linear", withCourseName[1].Title);
        Assert.Equal("Problemas Aplicados de Algebra Linear", withCourseName[2].Title);

        var withoutCourseName = extractor.Extract(null, null);
        Assert.Equal(3, withoutCourseName.Count);
        Assert.Equal("Fundamentos de Disciplina", withoutCourseName[0].Title);
    }

    [Fact]
    public void PdfTextExtractor_ExtractsTjAndTjArrayStringsAndHandlesFallbacks()
    {
        var pdfExtractor = new PdfTextExtractor();
        var fakePdf = "%PDF-1.4\nBT (Unidade 1: Matrizes \\(R^n\\)) Tj [(Sistemas) -10 (Lineares)] TJ ET";

        var extracted = pdfExtractor.ExtractText(Encoding.Latin1.GetBytes(fakePdf));

        Assert.Contains("Unidade 1: Matrizes (R^n)", extracted);
        Assert.Contains("SistemasLineares", extracted);

        Assert.Equal(string.Empty, pdfExtractor.ExtractText([]));
        Assert.Equal(string.Empty, pdfExtractor.ExtractText(Encoding.UTF8.GetBytes("%PDF-1.4\n%%EOF")));
        Assert.Equal("Plain text syllabus", pdfExtractor.ExtractText(Encoding.UTF8.GetBytes("Plain text syllabus")));
    }

    [Fact]
    public async Task SyllabusConceptExtractor_UsesDeterministicFallbackWhenNoAiKeyConfigured()
    {
        var extractor = CreateExtractor(configValues: [], handler: null);
        var request = new SyllabusExtractionRequest(
            "Estruturas de Dados",
            "1. Listas Ligadas\n2. Arvores Binarias\n3. Grafos",
            null,
            null);

        var result = await extractor.ExtractFromRequestAsync(request);

        Assert.Equal(SyllabusSource.Text, result.Source);
        Assert.Equal("deterministic-fallback", result.Provider);
        Assert.Equal(3, result.Concepts.Count);
        Assert.Equal("Listas Ligadas", result.Concepts[0].Title);
        Assert.Equal("Arvores Binarias", result.Concepts[1].Title);
        Assert.Equal("Grafos", result.Concepts[2].Title);
    }

    [Fact]
    public async Task SyllabusConceptExtractor_ExtractsFromBase64PdfWithPdfSource()
    {
        var extractor = CreateExtractor(configValues: [], handler: null);
        var fakePdfBytes = Encoding.Latin1.GetBytes("%PDF-1.4\nBT (Vetores e Espacos) Tj (Autovalores e Autovetores) Tj ET");
        var request = new SyllabusExtractionRequest(
            "Algebra Linear",
            null,
            "ementa.pdf",
            Convert.ToBase64String(fakePdfBytes));

        var result = await extractor.ExtractFromRequestAsync(request);

        Assert.Equal(SyllabusSource.Pdf, result.Source);
        Assert.Equal("deterministic-fallback", result.Provider);
        Assert.Equal(2, result.Concepts.Count);
        Assert.Equal("Vetores e Espacos", result.Concepts[0].Title);
        Assert.Equal("Autovalores e Autovetores", result.Concepts[1].Title);
    }

    [Fact]
    public async Task SyllabusConceptExtractor_UsesAiWhenConfiguredAndResponseSucceeds()
    {
        var aiResponseJson = JsonSerializer.Serialize(new
        {
            choices = new[]
            {
                new
                {
                    message = new
                    {
                        content = "Transformacoes Lineares\nEspacos Vetoriais"
                    }
                }
            }
        });

        var handler = new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(aiResponseJson, Encoding.UTF8, "application/json")
        });

        var extractor = CreateExtractor(
            configValues: new Dictionary<string, string?>
            {
                ["Ai:ApiKey"] = "test-key",
                ["Ai:Endpoint"] = "https://example.test/v1/chat/completions",
                ["Ai:Model"] = "gpt-4o-mini"
            },
            handler: handler);

        var result = await extractor.ExtractFromTextAsync(
            "Raw syllabus text",
            SyllabusSource.Text,
            "Algebra Linear");

        Assert.Equal(SyllabusSource.Ai, result.Source);
        Assert.Equal("ai", result.Provider);
        Assert.Equal(2, result.Concepts.Count);
        Assert.Equal("Transformacoes Lineares", result.Concepts[0].Title);
        Assert.Equal("Espacos Vetoriais", result.Concepts[1].Title);
    }

    [Fact]
    public async Task SyllabusConceptExtractor_FallsBackToDeterministicWhenAiReturnsError()
    {
        var handler = new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.InternalServerError));

        var extractor = CreateExtractor(
            configValues: new Dictionary<string, string?>
            {
                ["Ai:ApiKey"] = "test-key",
                ["Ai:Endpoint"] = "https://example.test/v1/chat/completions"
            },
            handler: handler);

        var result = await extractor.ExtractFromTextAsync(
            "1. Complexidade Assintotica\n2. Programacao Dinamica",
            SyllabusSource.Text,
            "Algoritmos");

        Assert.Equal(SyllabusSource.Text, result.Source);
        Assert.Equal("deterministic-fallback", result.Provider);
        Assert.Equal(2, result.Concepts.Count);
        Assert.Equal("Complexidade Assintotica", result.Concepts[0].Title);
        Assert.Equal("Programacao Dinamica", result.Concepts[1].Title);
    }

    [Fact]
    public async Task SyllabusConceptExtractor_UsesAiOrchestrationWhenConfiguredAndForwardsAuthorization()
    {
        HttpRequestMessage? capturedRequest = null;
        string? capturedBody = null;
        var orchestrationJson = JsonSerializer.Serialize(new
        {
            provider = "gemini",
            concepts = new[]
            {
                new { title = "Grafos Direcionados", summary = "Resumo", difficulty = "medium", prerequisites = Array.Empty<string>() },
                new { title = "Arvores Balanceadas", summary = "Resumo", difficulty = "hard", prerequisites = Array.Empty<string>() }
            }
        });

        var handler = new StubHttpMessageHandler(req =>
        {
            capturedRequest = req;
            capturedBody = req.Content?.ReadAsStringAsync().GetAwaiter().GetResult();
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(orchestrationJson, Encoding.UTF8, "application/json")
            };
        });

        var extractor = CreateExtractor(
            configValues: new Dictionary<string, string?>
            {
                ["Services:AiOrchestration:BaseUrl"] = "https://ai-orchestration.local"
            },
            handler: handler);

        var result = await extractor.ExtractFromTextAsync(
            "Ementa de Estruturas de Dados",
            SyllabusSource.Text,
            "Estruturas de Dados",
            authorizationHeader: "Bearer jwt-token-123");

        Assert.NotNull(capturedRequest);
        Assert.Equal("https://ai-orchestration.local/api/v1/ai/concepts/extractions", capturedRequest!.RequestUri?.ToString());
        Assert.Equal("Bearer jwt-token-123", capturedRequest.Headers.Authorization?.ToString());
        Assert.Contains("Estruturas de Dados", capturedBody);
        Assert.Equal(SyllabusSource.Ai, result.Source);
        Assert.Equal("gemini", result.Provider);
        Assert.Equal(2, result.Concepts.Count);
        Assert.Equal("Grafos Direcionados", result.Concepts[0].Title);
        Assert.Equal(0, result.Concepts[0].OrderIndex);
        Assert.Equal("Arvores Balanceadas", result.Concepts[1].Title);
        Assert.Equal(1, result.Concepts[1].OrderIndex);
    }

    [Fact]
    public async Task SyllabusConceptExtractor_FallsBackToLocalWhenAiOrchestrationFails()
    {
        var handler = new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.ServiceUnavailable));

        var extractor = CreateExtractor(
            configValues: new Dictionary<string, string?>
            {
                ["Services:AiOrchestration:BaseUrl"] = "https://ai-orchestration.local"
            },
            handler: handler);

        var result = await extractor.ExtractFromTextAsync(
            "1. Redes Neurais\n2. Regressao Logistica",
            SyllabusSource.Text,
            "Aprendizado de Maquina");

        Assert.Equal(SyllabusSource.Text, result.Source);
        Assert.Equal("deterministic-fallback", result.Provider);
        Assert.Equal(2, result.Concepts.Count);
        Assert.Equal("Redes Neurais", result.Concepts[0].Title);
        Assert.Equal("Regressao Logistica", result.Concepts[1].Title);
    }

    private static SyllabusConceptExtractor CreateExtractor(
        Dictionary<string, string?> configValues,
        HttpMessageHandler? handler)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(configValues)
            .Build();

        var httpClientFactory = new StubHttpClientFactory(handler ?? new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.NotFound)));

        return new SyllabusConceptExtractor(
            configuration,
            httpClientFactory,
            new PdfTextExtractor(),
            new DeterministicConceptExtractor(),
            NullLogger<SyllabusConceptExtractor>.Instance);
    }

    private sealed class StubHttpClientFactory(HttpMessageHandler handler) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new(handler, disposeHandler: false);
    }

    private sealed class StubHttpMessageHandler(Func<HttpRequestMessage, HttpResponseMessage> responder) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            => Task.FromResult(responder(request));
    }
}
