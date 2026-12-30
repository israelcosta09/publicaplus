using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using PublicaPlus.AiOrchestration.Service.Semantic.Gemini;
using Xunit;

namespace PublicaPlus.AiOrchestration.Tests.Unit;

public sealed class GeminiClientTests
{
    private sealed class StubHttpMessageHandler(
        Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> handler) : HttpMessageHandler
    {
        public int CallCount { get; private set; }
        public string? LastRequestBody { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            CallCount++;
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

    private static GeminiClient CreateClient(
        StubHttpMessageHandler handler,
        Dictionary<string, string?>? settings = null)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(settings ?? [])
            .Build();

        return new GeminiClient(
            new StubHttpClientFactory(handler),
            configuration,
            NullLogger<GeminiClient>.Instance);
    }

    [Fact]
    public void ResolveApiKey_ShouldTrimConfiguredKey()
    {
        var handler = new StubHttpMessageHandler((_, _) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)));
        var client = CreateClient(handler, new Dictionary<string, string?> { ["Ai:ApiKey"] = "  my-key-123  " });

        Assert.Equal("my-key-123", client.ResolveApiKey());
    }

    [Theory]
    [InlineData(null, GeminiClient.DefaultModel)]
    [InlineData("", GeminiClient.DefaultModel)]
    [InlineData("   ", GeminiClient.DefaultModel)]
    [InlineData("  gemini-2.5-pro  ", "gemini-2.5-pro")]
    public void ResolveModel_ShouldReturnTrimmedOrDefaultModel(string? configuredModel, string expected)
    {
        var handler = new StubHttpMessageHandler((_, _) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)));
        var client = CreateClient(handler, new Dictionary<string, string?> { ["Ai:Model"] = configuredModel });

        Assert.Equal(expected, client.ResolveModel());
    }

    [Theory]
    [InlineData("data:image/png;base64,QUJD", "QUJD")]
    [InlineData("  DATA:image/jpeg;base64,  REVGRw==  ", "REVGRw==")]
    [InlineData("  rawBase64Payload==  ", "rawBase64Payload==")]
    public void StripDataUriPrefix_ShouldNormalizeBase64Input(string input, string expected)
    {
        Assert.Equal(expected, GeminiClient.StripDataUriPrefix(input));
    }

    [Theory]
    [InlineData("""{}""")]
    [InlineData("""{"candidates": []}""")]
    [InlineData("""{"candidates": [{}]}""")]
    [InlineData("""{"candidates": [{"content": {"parts": []}}]}""")]
    [InlineData("""{"candidates": [{"content": {"parts": [{"text": "   "}]}}]}""")]
    [InlineData("""{"candidates": [{"content": {"parts": [{"text": 123}]}}]}""")]
    public void ExtractCandidateText_ShouldReturnNullForMalformedOrEmptyPayloads(string json)
    {
        using var doc = JsonDocument.Parse(json);

        Assert.Null(GeminiClient.ExtractCandidateText(doc.RootElement));
    }

    [Theory]
    [InlineData("```json\n{\"ok\":true}\n```", "{\"ok\":true}")]
    [InlineData("```\n{\"ok\":true}\n```", "{\"ok\":true}")]
    [InlineData("  {\"ok\":true}  ", "{\"ok\":true}")]
    public void ExtractCandidateText_ShouldStripMarkdownFencesAndTrim(string rawText, string expected)
    {
        var payload = JsonSerializer.Serialize(new
        {
            candidates = new[]
            {
                new { content = new { parts = new[] { new { text = rawText } } } }
            }
        });

        using var doc = JsonDocument.Parse(payload);

        Assert.Equal(expected, GeminiClient.ExtractCandidateText(doc.RootElement));
    }

    [Fact]
    public async Task SendRequestAsync_ShouldReturnNullWithoutHttpCall_WhenApiKeyIsMissing()
    {
        var handler = new StubHttpMessageHandler((_, _) =>
            throw new InvalidOperationException("HTTP should not be invoked without API key."));
        var client = CreateClient(handler, new Dictionary<string, string?> { ["Ai:ApiKey"] = "   " });

        // Only assert if GEMINI_API_KEY env var is not set in the host environment.
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("GEMINI_API_KEY")))
        {
            var result = await client.SendRequestAsync(new { test = true });
            Assert.Null(result);
            Assert.Equal(0, handler.CallCount);
        }
    }

    [Fact]
    public async Task SendRequestAsync_ShouldReturnNull_WhenHttpRequestThrowsException()
    {
        var handler = new StubHttpMessageHandler((_, _) =>
            throw new HttpRequestException("Simulated network failure"));
        var client = CreateClient(handler, new Dictionary<string, string?> { ["Ai:ApiKey"] = "test-key" });

        var result = await client.SendRequestAsync(new { test = true });

        Assert.Null(result);
        Assert.Equal(1, handler.CallCount);
    }

    [Fact]
    public async Task SendRequestAsync_ShouldPropagateOperationCanceledException()
    {
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        var handler = new StubHttpMessageHandler((_, ct) =>
        {
            ct.ThrowIfCancellationRequested();
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK));
        });
        var client = CreateClient(handler, new Dictionary<string, string?> { ["Ai:ApiKey"] = "test-key" });

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            client.SendRequestAsync(new { test = true }, cts.Token));
    }

    [Fact]
    public async Task GenerateJsonWithImageAsync_ShouldDefaultMimeTypeToImagePng_WhenBlank()
    {
        var responseJson = JsonSerializer.Serialize(new
        {
            candidates = new[]
            {
                new { content = new { parts = new[] { new { text = "{\"ok\":true}" } } } }
            }
        });

        var handler = new StubHttpMessageHandler((_, _) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(responseJson, Encoding.UTF8, "application/json")
        }));
        var client = CreateClient(handler, new Dictionary<string, string?> { ["Ai:ApiKey"] = "test-key" });

        var result = await client.GenerateJsonWithImageAsync(
            "system",
            "user",
            "data:image/png;base64,QUJDRA==",
            "   ");

        Assert.Equal("{\"ok\":true}", result);
        Assert.NotNull(handler.LastRequestBody);
        Assert.Contains("\"mime_type\":\"image/png\"", handler.LastRequestBody);
        Assert.Contains("\"data\":\"QUJDRA==\"", handler.LastRequestBody);
    }
}
