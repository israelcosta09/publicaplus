using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using PublicaPlus.SharedKernel.Application.Http;
using Xunit;

namespace PublicaPlus.AiOrchestration.Tests.Unit;

public sealed class ProblemDetailsExceptionMiddlewareTests
{
    [Fact]
    public async Task InvokeAsync_WhenArgumentExceptionThrown_Returns400WithRfc9457Fields()
    {
        var (statusCode, contentType, body) = await ExecuteMiddlewareAsync(
            new ArgumentException("Invalid query parameter."),
            Environments.Production,
            path: "/api/ai/prompts");

        Assert.Equal(StatusCodes.Status400BadRequest, statusCode);
        Assert.Equal(ProblemDetailsExceptionMiddleware.ProblemJsonContentType, contentType);

        using var doc = JsonDocument.Parse(body);
        var root = doc.RootElement;
        Assert.Equal("https://publicaplus.dev/problems/validation-error", root.GetProperty("type").GetString());
        Assert.Equal("One or more validation errors occurred.", root.GetProperty("title").GetString());
        Assert.Equal(400, root.GetProperty("status").GetInt32());
        Assert.Equal("Invalid query parameter.", root.GetProperty("detail").GetString());
        Assert.Equal("/api/ai/prompts", root.GetProperty("instance").GetString());
        Assert.False(string.IsNullOrWhiteSpace(root.GetProperty("traceId").GetString()));
    }

    [Fact]
    public async Task InvokeAsync_WhenArgumentOutOfRangeExceptionThrown_Returns400WithRfc9457Fields()
    {
        var (statusCode, contentType, body) = await ExecuteMiddlewareAsync(
            new ArgumentOutOfRangeException("pageSize", "Page size must be positive."),
            Environments.Production,
            path: "/api/ai/history");

        Assert.Equal(StatusCodes.Status400BadRequest, statusCode);
        Assert.Equal(ProblemDetailsExceptionMiddleware.ProblemJsonContentType, contentType);

        using var doc = JsonDocument.Parse(body);
        var root = doc.RootElement;
        Assert.Equal("https://publicaplus.dev/problems/validation-error", root.GetProperty("type").GetString());
        Assert.Equal("One or more validation errors occurred.", root.GetProperty("title").GetString());
        Assert.Equal(400, root.GetProperty("status").GetInt32());
        Assert.Contains("Page size must be positive.", root.GetProperty("detail").GetString());
        Assert.Equal("/api/ai/history", root.GetProperty("instance").GetString());
        Assert.False(string.IsNullOrWhiteSpace(root.GetProperty("traceId").GetString()));
    }

    [Fact]
    public async Task InvokeAsync_WhenUnauthorizedAccessExceptionThrown_Returns401()
    {
        var (statusCode, contentType, body) = await ExecuteMiddlewareAsync(
            new UnauthorizedAccessException("Missing bearer token."),
            Environments.Production,
            path: "/api/ai/secure");

        Assert.Equal(StatusCodes.Status401Unauthorized, statusCode);
        Assert.Equal(ProblemDetailsExceptionMiddleware.ProblemJsonContentType, contentType);

        using var doc = JsonDocument.Parse(body);
        var root = doc.RootElement;
        Assert.Equal("https://publicaplus.dev/problems/unauthorized", root.GetProperty("type").GetString());
        Assert.Equal(401, root.GetProperty("status").GetInt32());
        Assert.Equal("Missing bearer token.", root.GetProperty("detail").GetString());
        Assert.Equal("/api/ai/secure", root.GetProperty("instance").GetString());
        Assert.False(string.IsNullOrWhiteSpace(root.GetProperty("traceId").GetString()));
    }

    [Fact]
    public async Task InvokeAsync_WhenKeyNotFoundExceptionThrown_Returns404()
    {
        var (statusCode, contentType, body) = await ExecuteMiddlewareAsync(
            new KeyNotFoundException("Session not found."),
            Environments.Production,
            path: "/api/ai/sessions/42");

        Assert.Equal(StatusCodes.Status404NotFound, statusCode);
        Assert.Equal(ProblemDetailsExceptionMiddleware.ProblemJsonContentType, contentType);

        using var doc = JsonDocument.Parse(body);
        var root = doc.RootElement;
        Assert.Equal("https://publicaplus.dev/problems/not-found", root.GetProperty("type").GetString());
        Assert.Equal(404, root.GetProperty("status").GetInt32());
        Assert.Equal("Session not found.", root.GetProperty("detail").GetString());
        Assert.Equal("/api/ai/sessions/42", root.GetProperty("instance").GetString());
        Assert.False(string.IsNullOrWhiteSpace(root.GetProperty("traceId").GetString()));
    }

    [Fact]
    public async Task InvokeAsync_WhenInvalidOperationExceptionThrown_Returns409()
    {
        var (statusCode, contentType, body) = await ExecuteMiddlewareAsync(
            new InvalidOperationException("Resource is already finalized."),
            Environments.Production,
            path: "/api/ai/sessions/42/finalize");

        Assert.Equal(StatusCodes.Status409Conflict, statusCode);
        Assert.Equal(ProblemDetailsExceptionMiddleware.ProblemJsonContentType, contentType);

        using var doc = JsonDocument.Parse(body);
        var root = doc.RootElement;
        Assert.Equal("https://publicaplus.dev/problems/conflict", root.GetProperty("type").GetString());
        Assert.Equal(409, root.GetProperty("status").GetInt32());
        Assert.Equal("Resource is already finalized.", root.GetProperty("detail").GetString());
        Assert.Equal("/api/ai/sessions/42/finalize", root.GetProperty("instance").GetString());
        Assert.False(string.IsNullOrWhiteSpace(root.GetProperty("traceId").GetString()));
    }

    [Fact]
    public async Task InvokeAsync_WhenGenericExceptionThrownInDevelopment_Returns500WithInternalMessage()
    {
        const string internalSecret = "Npgsql connection string failed on host db-prod-01";
        var (statusCode, contentType, body) = await ExecuteMiddlewareAsync(
            new Exception(internalSecret),
            Environments.Development,
            path: "/api/ai/evaluate");

        Assert.Equal(StatusCodes.Status500InternalServerError, statusCode);
        Assert.Equal(ProblemDetailsExceptionMiddleware.ProblemJsonContentType, contentType);

        using var doc = JsonDocument.Parse(body);
        var root = doc.RootElement;
        Assert.Equal("https://publicaplus.dev/problems/internal-server-error", root.GetProperty("type").GetString());
        Assert.Equal(500, root.GetProperty("status").GetInt32());
        Assert.Equal(internalSecret, root.GetProperty("detail").GetString());
        Assert.Equal("/api/ai/evaluate", root.GetProperty("instance").GetString());
        Assert.False(string.IsNullOrWhiteSpace(root.GetProperty("traceId").GetString()));
    }

    [Fact]
    public async Task InvokeAsync_WhenGenericExceptionThrownInProduction_Returns500AndHidesInternalMessage()
    {
        const string internalSecret = "Npgsql connection string failed on host db-prod-01";
        var (statusCode, contentType, body) = await ExecuteMiddlewareAsync(
            new Exception(internalSecret),
            Environments.Production,
            path: "/api/ai/evaluate");

        Assert.Equal(StatusCodes.Status500InternalServerError, statusCode);
        Assert.Equal(ProblemDetailsExceptionMiddleware.ProblemJsonContentType, contentType);

        using var doc = JsonDocument.Parse(body);
        var root = doc.RootElement;
        Assert.Equal("https://publicaplus.dev/problems/internal-server-error", root.GetProperty("type").GetString());
        Assert.Equal(500, root.GetProperty("status").GetInt32());

        var detail = root.GetProperty("detail").GetString();
        Assert.NotNull(detail);
        Assert.DoesNotContain(internalSecret, detail);
        Assert.Equal("An internal server error occurred while processing the request.", detail);
        Assert.Equal("/api/ai/evaluate", root.GetProperty("instance").GetString());
        Assert.False(string.IsNullOrWhiteSpace(root.GetProperty("traceId").GetString()));
    }

    private static async Task<(int StatusCode, string? ContentType, string Body)> ExecuteMiddlewareAsync(
        Exception exceptionToThrow,
        string environmentName,
        string path)
    {
        var context = new DefaultHttpContext();
        context.Request.Method = HttpMethods.Post;
        context.Request.Path = path;
        context.TraceIdentifier = "test-trace-id-123";
        context.Response.Body = new MemoryStream();

        var middleware = new ProblemDetailsExceptionMiddleware(
            next: _ => throw exceptionToThrow,
            logger: NullLogger<ProblemDetailsExceptionMiddleware>.Instance,
            environment: new FakeHostEnvironment(environmentName));

        await middleware.InvokeAsync(context);

        context.Response.Body.Position = 0;
        using var reader = new StreamReader(context.Response.Body);
        var body = await reader.ReadToEndAsync();

        return (context.Response.StatusCode, context.Response.ContentType, body);
    }

    private sealed class FakeHostEnvironment(string environmentName) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = environmentName;
        public string ApplicationName { get; set; } = "PublicaPlus.Tests";
        public string ContentRootPath { get; set; } = string.Empty;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
