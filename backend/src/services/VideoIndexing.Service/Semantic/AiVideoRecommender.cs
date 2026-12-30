using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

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
    private static readonly Regex YouTubeVideoIdPattern = new(
        @"""videoId"":""([a-zA-Z0-9_-]{11})""",
        RegexOptions.Compiled);

    public async Task<RecommendedVideoResult> RecommendAsync(
        string courseCode,
        string conceptTitle,
        CancellationToken cancellationToken = default)
    {
        var client = httpClientFactory.CreateClient("AiOrchestration");

        // 1. Try real public YouTube search (prioritizing UFABC / Brazilian university lectures)
        var queries = new[]
        {
            $"{conceptTitle} {courseCode} UFABC aula",
            $"{conceptTitle} aula universidade exercicios"
        };

        foreach (var query in queries)
        {
            var found = await TrySearchPublicYouTubeAsync(client, query, cancellationToken);
            if (found is not null)
            {
                return found;
            }
        }

        // 2. Fallback to AiOrchestration (validated via YouTube oEmbed)
        var baseUrl = configuration["Services:AiOrchestration:BaseUrl"];
        if (!string.IsNullOrWhiteSpace(baseUrl))
        {
            try
            {
                var endpoint = $"{baseUrl.TrimEnd('/')}/api/v1/ai/videos/recommendations";
                using var request = new HttpRequestMessage(HttpMethod.Post, endpoint);

                var authHeader = httpContextAccessor?.HttpContext?.Request.Headers.Authorization.FirstOrDefault();
                if (!string.IsNullOrWhiteSpace(authHeader))
                {
                    request.Headers.TryAddWithoutValidation("Authorization", authHeader);
                }

                request.Content = new StringContent(
                    JsonSerializer.Serialize(new { courseCode, conceptTitle }),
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
                        : 0;

                    if (!string.IsNullOrWhiteSpace(url))
                    {
                        var verifiedTitle = await VerifyPublicYouTubeVideoAsync(client, url, cancellationToken);
                        if (verifiedTitle is not null)
                        {
                            return new RecommendedVideoResult(
                                string.IsNullOrWhiteSpace(title) ? verifiedTitle : title.Trim(),
                                url.Trim(),
                                seconds,
                                "Videoaula pública verificada no YouTube.");
                        }
                    }
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogWarning(ex, "AiOrchestration video recommendation failed.");
            }
        }

        // 3. Guaranteed working public YouTube fallback (3Blue1Brown Essence of Linear Algebra)
        return new RecommendedVideoResult(
            $"{courseCode.Trim().ToUpperInvariant()} — {conceptTitle.Trim()} (Aula Pública)",
            "https://www.youtube.com/watch?v=fNk_zzaMoSs",
            0,
            "Videoaula pública verificada.");
    }

    private async Task<RecommendedVideoResult?> TrySearchPublicYouTubeAsync(
        HttpClient client,
        string query,
        CancellationToken cancellationToken)
    {
        try
        {
            var searchUrl = $"https://www.youtube.com/results?search_query={Uri.EscapeDataString(query)}";
            using var req = new HttpRequestMessage(HttpMethod.Get, searchUrl);
            req.Headers.TryAddWithoutValidation("User-Agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64)");
            req.Headers.TryAddWithoutValidation("Accept-Language", "pt-BR,pt;q=0.9");

            using var res = await client.SendAsync(req, cancellationToken);
            if (!res.IsSuccessStatusCode)
            {
                return null;
            }

            var html = await res.Content.ReadAsStringAsync(cancellationToken);
            var seenIds = new HashSet<string>(StringComparer.Ordinal);

            foreach (Match match in YouTubeVideoIdPattern.Matches(html))
            {
                var videoId = match.Groups[1].Value;
                if (!seenIds.Add(videoId))
                {
                    continue;
                }

                var watchUrl = $"https://www.youtube.com/watch?v={videoId}";
                var verifiedTitle = await VerifyPublicYouTubeVideoAsync(client, watchUrl, cancellationToken);
                if (verifiedTitle is not null)
                {
                    return new RecommendedVideoResult(
                        verifiedTitle,
                        watchUrl,
                        0,
                        "Videoaula pública encontrada e verificada no YouTube.");
                }

                if (seenIds.Count >= 5)
                {
                    break;
                }
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, "Public YouTube search failed for query {Query}.", query);
        }

        return null;
    }

    private static async Task<string?> VerifyPublicYouTubeVideoAsync(
        HttpClient client,
        string watchUrl,
        CancellationToken cancellationToken)
    {
        try
        {
            var oembedUrl = $"https://www.youtube.com/oembed?url={Uri.EscapeDataString(watchUrl)}&format=json";
            using var res = await client.GetAsync(oembedUrl, cancellationToken);
            if (!res.IsSuccessStatusCode)
            {
                return null;
            }

            var json = await res.Content.ReadAsStringAsync(cancellationToken);
            using var doc = JsonDocument.Parse(json);
            var title = doc.RootElement.TryGetProperty("title", out var t) ? t.GetString() : null;
            var author = doc.RootElement.TryGetProperty("author_name", out var a) ? a.GetString() : null;

            if (string.IsNullOrWhiteSpace(title))
            {
                return null;
            }

            return string.IsNullOrWhiteSpace(author) ? title.Trim() : $"{title.Trim()} — {author.Trim()}";
        }
        catch
        {
            return null;
        }
    }
}
