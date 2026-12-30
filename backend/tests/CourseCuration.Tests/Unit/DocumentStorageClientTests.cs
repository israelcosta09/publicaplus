using System.Net;
using System.Text;
using Microsoft.Extensions.Logging.Abstractions;
using PublicaPlus.CourseCuration.Service.Semantic.Documents;
using Xunit;

namespace PublicaPlus.CourseCuration.Tests.Unit;

public sealed class DocumentStorageClientTests
{
    [Fact]
    public async Task UploadTemporaryAsync_UploadsMultipartAndForwardsAuthorizationReturningGuid()
    {
        var expectedId = Guid.NewGuid();
        HttpRequestMessage? capturedRequest = null;
        string? capturedBody = null;
        string? capturedAuth = null;

        var handler = new StubHttpMessageHandler(async (request, ct) =>
        {
            capturedRequest = request;
            capturedAuth = request.Headers.TryGetValues("Authorization", out var values)
                ? string.Join(",", values)
                : null;
            capturedBody = request.Content is null
                ? null
                : await request.Content.ReadAsStringAsync(ct);

            return new HttpResponseMessage(HttpStatusCode.Created)
            {
                Content = new StringContent(
                    $"{{\"id\":\"{expectedId:D}\"}}",
                    Encoding.UTF8,
                    "application/json")
            };
        });

        using var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri("https://docs.local/")
        };
        var client = new DocumentStorageClient(httpClient, NullLogger<DocumentStorageClient>.Instance);

        await using var stream = new MemoryStream(Encoding.UTF8.GetBytes("%PDF-1.7-syllabus"));
        var result = await client.UploadTemporaryAsync(
            stream,
            "plano-ensino.pdf",
            "application/pdf",
            "syllabus",
            60,
            "Bearer curation-token");

        Assert.Equal(expectedId, result);
        Assert.NotNull(capturedRequest);
        Assert.Equal(HttpMethod.Post, capturedRequest!.Method);
        Assert.Equal("https://docs.local/api/v1/documents", capturedRequest.RequestUri?.ToString());
        Assert.Equal("Bearer curation-token", capturedAuth);
        Assert.NotNull(capturedBody);
        Assert.Contains("name=file", capturedBody);
        Assert.Contains("plano-ensino.pdf", capturedBody);
        Assert.Contains("name=category", capturedBody);
        Assert.Contains("syllabus", capturedBody);
        Assert.Contains("name=ttlMinutes", capturedBody);
        Assert.Contains("60", capturedBody);
        Assert.Contains("%PDF-1.7-syllabus", capturedBody);
    }

    [Fact]
    public async Task UploadTemporaryAsync_WhenFileNameBlank_FallsBackToSyllabusPdf()
    {
        var expectedId = Guid.NewGuid();
        string? capturedBody = null;

        var handler = new StubHttpMessageHandler(async (request, ct) =>
        {
            capturedBody = request.Content is null
                ? null
                : await request.Content.ReadAsStringAsync(ct);

            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(
                    $"{{\"Id\":\"{expectedId:D}\"}}",
                    Encoding.UTF8,
                    "application/json")
            };
        });

        using var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri("https://docs.local/")
        };
        var client = new DocumentStorageClient(httpClient, NullLogger<DocumentStorageClient>.Instance);

        await using var stream = new MemoryStream("pdf"u8.ToArray());
        var result = await client.UploadTemporaryAsync(
            stream,
            "   ",
            "",
            "syllabus",
            null,
            null);

        Assert.Equal(expectedId, result);
        Assert.NotNull(capturedBody);
        Assert.Contains("syllabus.pdf", capturedBody);
    }

    [Fact]
    public async Task UploadTemporaryAsync_WhenUnconfigured_ReturnsNullWithoutSendingRequest()
    {
        var called = false;
        var handler = new StubHttpMessageHandler((_, _) =>
        {
            called = true;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK));
        });

        using var httpClient = new HttpClient(handler);
        var client = new DocumentStorageClient(httpClient, NullLogger<DocumentStorageClient>.Instance);

        await using var stream = new MemoryStream("pdf"u8.ToArray());
        var result = await client.UploadTemporaryAsync(
            stream,
            "plano.pdf",
            "application/pdf",
            "syllabus",
            15,
            "Bearer token");

        Assert.Null(result);
        Assert.False(called);
    }

    [Fact]
    public async Task UploadTemporaryAsync_WhenHttpErrorOrNetworkFailure_ReturnsNullGracefully()
    {
        var errorHandler = new StubHttpMessageHandler((_, _) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.BadGateway)));
        using var errorHttp = new HttpClient(errorHandler)
        {
            BaseAddress = new Uri("https://docs.local/")
        };
        var errorClient = new DocumentStorageClient(errorHttp, NullLogger<DocumentStorageClient>.Instance);

        await using var stream1 = new MemoryStream("pdf"u8.ToArray());
        var errorResult = await errorClient.UploadTemporaryAsync(
            stream1, "plano.pdf", "application/pdf", "syllabus", 15, null);
        Assert.Null(errorResult);

        var throwingHandler = new StubHttpMessageHandler((_, _) =>
            throw new HttpRequestException("Service unavailable"));
        using var throwingHttp = new HttpClient(throwingHandler)
        {
            BaseAddress = new Uri("https://docs.local/")
        };
        var throwingClient = new DocumentStorageClient(throwingHttp, NullLogger<DocumentStorageClient>.Instance);

        await using var stream2 = new MemoryStream("pdf"u8.ToArray());
        var exceptionResult = await throwingClient.UploadTemporaryAsync(
            stream2, "plano.pdf", "application/pdf", "syllabus", 15, null);
        Assert.Null(exceptionResult);
    }

    [Fact]
    public async Task DisposeAsync_CallsDeleteEndpointAndForwardsAuthorization()
    {
        var docId = Guid.NewGuid();
        HttpRequestMessage? capturedRequest = null;
        string? capturedAuth = null;

        var handler = new StubHttpMessageHandler((request, _) =>
        {
            capturedRequest = request;
            capturedAuth = request.Headers.TryGetValues("Authorization", out var values)
                ? string.Join(",", values)
                : null;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NoContent));
        });

        using var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri("https://docs.local/")
        };
        var client = new DocumentStorageClient(httpClient, NullLogger<DocumentStorageClient>.Instance);

        await client.DisposeAsync(docId, "Bearer delete-token");

        Assert.NotNull(capturedRequest);
        Assert.Equal(HttpMethod.Delete, capturedRequest!.Method);
        Assert.Equal($"https://docs.local/api/v1/documents/{docId:D}", capturedRequest.RequestUri?.ToString());
        Assert.Equal("Bearer delete-token", capturedAuth);
    }

    [Fact]
    public async Task DisposeAsync_WhenUnconfiguredOrHttpError_DoesNotThrow()
    {
        var called = false;
        var unconfiguredHandler = new StubHttpMessageHandler((_, _) =>
        {
            called = true;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NoContent));
        });

        using var unconfiguredHttp = new HttpClient(unconfiguredHandler);
        var unconfiguredClient = new DocumentStorageClient(unconfiguredHttp, NullLogger<DocumentStorageClient>.Instance);
        await unconfiguredClient.DisposeAsync(Guid.NewGuid(), "Bearer token");
        Assert.False(called);

        var failingHandler = new StubHttpMessageHandler((_, _) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound)));
        using var failingHttp = new HttpClient(failingHandler)
        {
            BaseAddress = new Uri("https://docs.local/")
        };
        var failingClient = new DocumentStorageClient(failingHttp, NullLogger<DocumentStorageClient>.Instance);
        await failingClient.DisposeAsync(Guid.NewGuid(), null);
    }

    private sealed class StubHttpMessageHandler(
        Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> responder)
        : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
            => responder(request, cancellationToken);
    }
}
