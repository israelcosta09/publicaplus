using System.Net.Http.Json;
using System.Text.Json;

namespace PublicaPlus.AiOrchestration.Service.Semantic.Gemini;

public sealed class GeminiClient(
    IHttpClientFactory httpClientFactory,
    IConfiguration configuration,
    ILogger<GeminiClient> logger)
{
    public const string HttpClientName = "Gemini";
    public const string DefaultModel = "gemini-3.5-flash-lite";

    public string? ResolveApiKey()
    {
        var configuredKey = configuration["Ai:ApiKey"];
        if (!string.IsNullOrWhiteSpace(configuredKey))
        {
            return configuredKey.Trim();
        }

        var envKey = Environment.GetEnvironmentVariable("GEMINI_API_KEY");
        return string.IsNullOrWhiteSpace(envKey) ? null : envKey.Trim();
    }

    public string ResolveModel()
    {
        var configuredModel = configuration["Ai:Model"];
        return string.IsNullOrWhiteSpace(configuredModel) ? DefaultModel : configuredModel.Trim();
    }

    public Task<string?> GenerateJsonAsync(
        string systemInstruction,
        string userPrompt,
        CancellationToken cancellationToken = default)
    {
        var payload = new
        {
            system_instruction = new
            {
                parts = new object[] { new { text = systemInstruction } }
            },
            contents = new object[]
            {
                new
                {
                    role = "user",
                    parts = new object[] { new { text = userPrompt } }
                }
            },
            generationConfig = new
            {
                temperature = 0.2,
                responseMimeType = "application/json"
            }
        };

        return SendRequestAsync(payload, cancellationToken);
    }

    public Task<string?> GenerateJsonWithImageAsync(
        string systemInstruction,
        string userPrompt,
        string base64Image,
        string mimeType,
        CancellationToken cancellationToken = default)
    {
        var normalizedMimeType = string.IsNullOrWhiteSpace(mimeType) ? "image/png" : mimeType.Trim();
        var cleanedBase64 = StripDataUriPrefix(base64Image);

        var payload = new
        {
            system_instruction = new
            {
                parts = new object[] { new { text = systemInstruction } }
            },
            contents = new object[]
            {
                new
                {
                    role = "user",
                    parts = new object[]
                    {
                        new { text = userPrompt },
                        new
                        {
                            inline_data = new
                            {
                                mime_type = normalizedMimeType,
                                data = cleanedBase64
                            }
                        }
                    }
                }
            },
            generationConfig = new
            {
                temperature = 0.2,
                responseMimeType = "application/json"
            }
        };

        return SendRequestAsync(payload, cancellationToken);
    }

    public async Task<string?> SendRequestAsync(object payload, CancellationToken cancellationToken = default)
    {
        var apiKey = ResolveApiKey();
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            logger.LogInformation("Gemini API key not configured. Falling back to deterministic provider.");
            return null;
        }

        var model = ResolveModel();
        var endpoint = $"https://generativelanguage.googleapis.com/v1beta/models/{Uri.EscapeDataString(model)}:generateContent";

        try
        {
            var client = httpClientFactory.CreateClient(HttpClientName);
            using var request = new HttpRequestMessage(HttpMethod.Post, endpoint)
            {
                Content = JsonContent.Create(payload)
            };
            request.Headers.TryAddWithoutValidation("x-goog-api-key", apiKey);

            using var response = await client.SendAsync(request, cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning(
                    "Gemini API request failed with status code {StatusCode} for model {Model}.",
                    (int)response.StatusCode,
                    model);
                return null;
            }

            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);

            return ExtractCandidateText(document.RootElement);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, "Gemini API request threw an exception for model {Model}.", model);
            return null;
        }
    }

    public static string StripDataUriPrefix(string base64Input)
    {
        var trimmed = base64Input.Trim();
        var commaIndex = trimmed.IndexOf(',');
        if (trimmed.StartsWith("data:", StringComparison.OrdinalIgnoreCase) && commaIndex >= 0)
        {
            return trimmed[(commaIndex + 1)..].Trim();
        }

        return trimmed;
    }

    public static string? ExtractCandidateText(JsonElement root)
    {
        if (!root.TryGetProperty("candidates", out var candidates) ||
            candidates.ValueKind != JsonValueKind.Array ||
            candidates.GetArrayLength() == 0)
        {
            return null;
        }

        var firstCandidate = candidates[0];
        if (!firstCandidate.TryGetProperty("content", out var content) ||
            !content.TryGetProperty("parts", out var parts) ||
            parts.ValueKind != JsonValueKind.Array ||
            parts.GetArrayLength() == 0)
        {
            return null;
        }

        if (!parts[0].TryGetProperty("text", out var textElement) ||
            textElement.ValueKind != JsonValueKind.String)
        {
            return null;
        }

        var rawText = textElement.GetString();
        if (string.IsNullOrWhiteSpace(rawText))
        {
            return null;
        }

        var cleaned = rawText.Trim();
        if (cleaned.StartsWith("```json", StringComparison.OrdinalIgnoreCase))
        {
            cleaned = cleaned[7..].Trim();
        }
        else if (cleaned.StartsWith("```", StringComparison.Ordinal))
        {
            cleaned = cleaned[3..].Trim();
        }

        if (cleaned.EndsWith("```", StringComparison.Ordinal))
        {
            cleaned = cleaned[..^3].Trim();
        }

        return cleaned;
    }
}
