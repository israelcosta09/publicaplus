using System.Text;
using System.Text.Json;

namespace PublicaPlus.VideoIndexing.Service.Semantic;

public sealed record RecommendedVideoResult(
    string Title,
    string VideoUrl,
    int StartSeconds,
    string Note);

public sealed class AiVideoRecommender(
    IConfiguration configuration,
    IHttpClientFactory httpClientFactory,
    ILogger<AiVideoRecommender> logger,
    IHttpContextAccessor? httpContextAccessor = null)
{
    public async Task<RecommendedVideoResult> RecommendAsync(
        string courseCode,
        string conceptTitle,
        CancellationToken cancellationToken = default)
    {
        var baseUrl = configuration["Services:AiOrchestration:BaseUrl"];
        if (!string.IsNullOrWhiteSpace(baseUrl))
        {
            try
            {
                var client = httpClientFactory.CreateClient("AiOrchestration");
                var endpoint = $"{baseUrl.TrimEnd('/')}/api/v1/ai/videos/recommendations";
                using var request = new HttpRequestMessage(HttpMethod.Post, endpoint);

                var authHeader = httpContextAccessor?.HttpContext?.Request.Headers.Authorization.FirstOrDefault();
                if (!string.IsNullOrWhiteSpace(authHeader))
                {
                    request.Headers.TryAddWithoutValidation("Authorization", authHeader);
                }

                request.Content = new StringContent(
                    JsonSerializer.Serialize(new
                    {
                        courseCode,
                        conceptTitle
                    }),
                    Encoding.UTF8,
                    "application/json");

                using var response = await client.SendAsync(request, cancellationToken);
                if (response.IsSuccessStatusCode)
                {
                    var body = await response.Content.ReadAsStringAsync(cancellationToken);
                    using var doc = JsonDocument.Parse(body);
                    var root = doc.RootElement;

                    var title = root.TryGetProperty("title", out var t) ? t.GetString() : null;
                    var url = root.TryGetProperty("videoUrl", out var u) ? u.GetString() : null;
                    var seconds = root.TryGetProperty("startSeconds", out var s) && s.TryGetInt32(out var parsedSec)
                        ? Math.Max(0, parsedSec)
                        : 120;

                    if (!string.IsNullOrWhiteSpace(title) && !string.IsNullOrWhiteSpace(url))
                    {
                        return new RecommendedVideoResult(
                            title.Trim(),
                            url.Trim(),
                            seconds,
                            "Recomendado automaticamente pela IA no minuto do conceito.");
                    }
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogWarning(ex, "AiOrchestration video recommendation failed; using local fallback.");
            }
        }

        return new RecommendedVideoResult(
            $"{courseCode.Trim().ToUpperInvariant()} — {conceptTitle.Trim()} (Aula Guiada)",
            "https://www.youtube.com/watch?v=TrcCbdWwCBc",
            185,
            "Videoaula inicial indexada automaticamente.");
    }
}
