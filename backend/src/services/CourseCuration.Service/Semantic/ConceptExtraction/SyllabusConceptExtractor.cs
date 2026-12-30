using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using PublicaPlus.CourseCuration.Service.Domain.Courses;
using PublicaPlus.CourseCuration.Service.Semantic.ConceptExtraction.Models;

namespace PublicaPlus.CourseCuration.Service.Semantic.ConceptExtraction;

public sealed class SyllabusConceptExtractor(
    IConfiguration configuration,
    IHttpClientFactory httpClientFactory,
    PdfTextExtractor pdfTextExtractor,
    DeterministicConceptExtractor deterministicExtractor,
    ILogger<SyllabusConceptExtractor> logger)
{
    public async Task<SyllabusExtractionResult> ExtractFromRequestAsync(
        SyllabusExtractionRequest request,
        CancellationToken cancellationToken = default)
    {
        var source = SyllabusSource.Text;
        var text = request.SyllabusText ?? string.Empty;

        if (!string.IsNullOrWhiteSpace(request.Base64Pdf))
        {
            source = SyllabusSource.Pdf;
            var pdfBytes = Convert.FromBase64String(request.Base64Pdf);
            var extractedPdfText = pdfTextExtractor.ExtractText(pdfBytes);
            text = string.IsNullOrWhiteSpace(text)
                ? extractedPdfText
                : $"{text}\n{extractedPdfText}";
        }

        return await ExtractFromTextAsync(text, source, request.CourseName, cancellationToken);
    }

    public async Task<SyllabusExtractionResult> ExtractFromPdfBytesAsync(
        byte[] pdfBytes,
        string? courseName = null,
        CancellationToken cancellationToken = default)
    {
        var text = pdfTextExtractor.ExtractText(pdfBytes);
        return await ExtractFromTextAsync(text, SyllabusSource.Pdf, courseName, cancellationToken);
    }

    public async Task<SyllabusExtractionResult> ExtractFromTextAsync(
        string? syllabusText,
        SyllabusSource baseSource,
        string? courseName = null,
        CancellationToken cancellationToken = default)
    {
        var apiKey = configuration["Ai:ApiKey"]
            ?? configuration["OpenAI:ApiKey"]
            ?? Environment.GetEnvironmentVariable("OPENAI_API_KEY");
        var endpoint = configuration["Ai:Endpoint"] ?? "https://api.openai.com/v1/chat/completions";
        var model = configuration["Ai:Model"] ?? "gpt-4o-mini";

        if (!string.IsNullOrWhiteSpace(apiKey) && !string.IsNullOrWhiteSpace(syllabusText))
        {
            var aiConcepts = await TryExtractWithAiAsync(
                endpoint,
                model,
                apiKey,
                syllabusText,
                courseName,
                cancellationToken);

            if (aiConcepts.Count > 0)
            {
                return new SyllabusExtractionResult(SyllabusSource.Ai, "ai", aiConcepts);
            }
        }

        var fallbackConcepts = deterministicExtractor.Extract(syllabusText, courseName);
        return new SyllabusExtractionResult(baseSource, "deterministic-fallback", fallbackConcepts);
    }

    public async Task<IReadOnlyList<ExtractedConcept>> TryExtractWithAiAsync(
        string endpoint,
        string model,
        string apiKey,
        string syllabusText,
        string? courseName,
        CancellationToken cancellationToken)
    {
        try
        {
            var client = httpClientFactory.CreateClient("SyllabusAi");
            using var httpRequest = new HttpRequestMessage(HttpMethod.Post, endpoint);
            httpRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);

            var payload = new
            {
                model,
                temperature = 0.2,
                messages = new object[]
                {
                    new
                    {
                        role = "system",
                        content = "Extract concise academic concepts from the syllabus. Return one concept title per line, no numbering or commentary."
                    },
                    new
                    {
                        role = "user",
                        content = $"Course: {courseName ?? "Unspecified"}\nSyllabus:\n{syllabusText}"
                    }
                }
            };

            httpRequest.Content = new StringContent(
                JsonSerializer.Serialize(payload),
                Encoding.UTF8,
                "application/json");

            using var response = await client.SendAsync(httpRequest, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning(
                    "AI concept extraction returned status {StatusCode}; falling back to deterministic extractor.",
                    response.StatusCode);
                return [];
            }

            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            using var document = JsonDocument.Parse(body);
            var content = document.RootElement
                .GetProperty("choices")[0]
                .GetProperty("message")
                .GetProperty("content")
                .GetString();

            return deterministicExtractor.Extract(content, courseName);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "AI concept extraction failed; falling back to deterministic extractor.");
            return [];
        }
    }
}
