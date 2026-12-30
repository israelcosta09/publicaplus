using System.Globalization;
using System.Net.Http.Headers;
using System.Text.Json;

namespace PublicaPlus.DegreePlanning.Service.Semantic.Documents;

public sealed class DocumentStorageClient(
    HttpClient httpClient,
    ILogger<DocumentStorageClient> logger,
    IHttpContextAccessor? httpContextAccessor = null)
{
    public async Task<Guid?> UploadTemporaryAsync(
        Stream stream,
        string fileName,
        string contentType,
        string category,
        int? ttlMinutes,
        string? authorizationHeader = null,
        CancellationToken cancellationToken = default)
    {
        if (httpClient.BaseAddress is null)
        {
            return null;
        }

        try
        {
            using var form = new MultipartFormDataContent();
            using var fileContent = new StreamContent(stream);
            fileContent.Headers.ContentType = new MediaTypeHeaderValue(
                string.IsNullOrWhiteSpace(contentType) ? "application/pdf" : contentType);

            var safeFileName = string.IsNullOrWhiteSpace(fileName) ? "document.pdf" : fileName;
            form.Add(fileContent, "file", safeFileName);
            form.Add(new StringContent(category), "category");

            if (ttlMinutes.HasValue)
            {
                form.Add(
                    new StringContent(ttlMinutes.Value.ToString(CultureInfo.InvariantCulture)),
                    "ttlMinutes");
            }

            using var request = new HttpRequestMessage(HttpMethod.Post, "api/v1/documents")
            {
                Content = form
            };

            var resolvedAuthorization = ResolveAuthorizationHeader(authorizationHeader);
            if (!string.IsNullOrWhiteSpace(resolvedAuthorization))
            {
                request.Headers.TryAddWithoutValidation("Authorization", resolvedAuthorization);
            }

            using var response = await httpClient.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning(
                    "DocumentManagement upload returned status code {StatusCode} for category {Category}.",
                    (int)response.StatusCode,
                    category);
                return null;
            }

            await using var responseStream = await response.Content.ReadAsStreamAsync(cancellationToken);
            using var json = await JsonDocument.ParseAsync(responseStream, cancellationToken: cancellationToken);

            if (json.RootElement.TryGetProperty("id", out var idElement) &&
                Guid.TryParse(idElement.GetString(), out var parsedId))
            {
                return parsedId;
            }

            if (json.RootElement.TryGetProperty("Id", out var pascalIdElement) &&
                Guid.TryParse(pascalIdElement.GetString(), out var parsedPascalId))
            {
                return parsedPascalId;
            }

            return null;
        }
        catch (Exception ex)
        {
            logger.LogWarning(
                ex,
                "Failed to upload temporary document to DocumentManagement for category {Category}.",
                category);
            return null;
        }
    }

    public async Task DisposeAsync(
        Guid documentId,
        string? authorizationHeader = null,
        CancellationToken cancellationToken = default)
    {
        if (httpClient.BaseAddress is null)
        {
            return;
        }

        try
        {
            using var request = new HttpRequestMessage(
                HttpMethod.Delete,
                $"api/v1/documents/{documentId:D}");

            var resolvedAuthorization = ResolveAuthorizationHeader(authorizationHeader);
            if (!string.IsNullOrWhiteSpace(resolvedAuthorization))
            {
                request.Headers.TryAddWithoutValidation("Authorization", resolvedAuthorization);
            }

            using var response = await httpClient.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning(
                    "DocumentManagement disposal returned status code {StatusCode} for document {DocumentId}.",
                    (int)response.StatusCode,
                    documentId);
            }
        }
        catch (Exception ex)
        {
            logger.LogWarning(
                ex,
                "Failed to dispose document {DocumentId} in DocumentManagement.",
                documentId);
        }
    }

    private string? ResolveAuthorizationHeader(string? authorizationHeader) =>
        authorizationHeader ?? httpContextAccessor?.HttpContext?.Request.Headers.Authorization.FirstOrDefault();
}
