using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using PublicaPlus.StudyNotebook.Service.Semantic.OcrDiagnostic.Models;

namespace PublicaPlus.StudyNotebook.Service.Semantic.OcrDiagnostic;

public sealed class OcrDiagnosticEvaluator
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly HttpClient? _httpClient;
    private readonly ILogger<OcrDiagnosticEvaluator>? _logger;
    private readonly IHttpContextAccessor? _httpContextAccessor;

    public OcrDiagnosticEvaluator()
    {
    }

    public OcrDiagnosticEvaluator(
        HttpClient httpClient,
        ILogger<OcrDiagnosticEvaluator>? logger = null,
        IHttpContextAccessor? httpContextAccessor = null)
    {
        _httpClient = httpClient;
        _logger = logger;
        _httpContextAccessor = httpContextAccessor;
    }

    public Task<OcrDiagnosticResult> EvaluateAsync(
        OcrDiagnosticInput input,
        CancellationToken cancellationToken)
        => EvaluateAsync(input, authorizationHeader: null, cancellationToken);

    public async Task<OcrDiagnosticResult> EvaluateAsync(
        OcrDiagnosticInput input,
        string? authorizationHeader = null,
        CancellationToken cancellationToken = default)
    {
        if (_httpClient is null ||
            _httpClient.BaseAddress is null ||
            string.IsNullOrWhiteSpace(input.OcrImageBase64))
        {
            return Evaluate(input);
        }

        try
        {
            var (imageBase64, mimeType) = ParseBase64Image(input.OcrImageBase64);
            var contextParts = new List<string>
            {
                $"Curso: {input.CourseCode}",
                $"Conceito: {input.ConceptTitle}",
                $"Enunciado: {input.Prompt}"
            };

            if (!string.IsNullOrWhiteSpace(input.StudentAnswerText))
            {
                contextParts.Add($"Resposta em texto: {input.StudentAnswerText.Trim()}");
            }

            var payload = new AiOcrDiagnosticInferenceRequest(
                imageBase64,
                mimeType,
                string.Join("\n", contextParts),
                string.IsNullOrWhiteSpace(input.ExpectedKeySteps) ? null : input.ExpectedKeySteps);

            using var request = new HttpRequestMessage(HttpMethod.Post, "api/v1/ai/ocr/diagnostics")
            {
                Content = JsonContent.Create(payload, options: JsonOptions)
            };

            var resolvedAuthorization = authorizationHeader
                ?? _httpContextAccessor?.HttpContext?.Request.Headers.Authorization.FirstOrDefault();

            if (!string.IsNullOrWhiteSpace(resolvedAuthorization))
            {
                request.Headers.TryAddWithoutValidation("Authorization", resolvedAuthorization);
            }

            using var response = await _httpClient.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                _logger?.LogWarning(
                    "AiOrchestration OCR diagnostic returned status {StatusCode}; falling back to local evaluator.",
                    (int)response.StatusCode);
                return Evaluate(input);
            }

            var aiResponse = await response.Content.ReadFromJsonAsync<AiOcrDiagnosticInferenceResponse>(
                JsonOptions,
                cancellationToken);

            if (aiResponse is null)
            {
                return Evaluate(input);
            }

            var masteryStatus = aiResponse.IsCorrect ? "MASTERED" : "PARTIAL";

            var strengths = new List<string>();
            if (!string.IsNullOrWhiteSpace(aiResponse.DiagnosticSummary))
            {
                strengths.Add(aiResponse.DiagnosticSummary.Trim());
            }
            else
            {
                strengths.Add("Imagem manuscrita analisada via diagnóstico OCR multimodal.");
            }

            var conceptualGap = aiResponse.DetectedErrors is { Count: > 0 }
                ? string.Join("; ", aiResponse.DetectedErrors)
                : aiResponse.IsCorrect
                    ? "Nenhuma lacuna conceitual crítica detectada."
                    : "Revise os passos intermediários da resolução.";

            var nextHint = !string.IsNullOrWhiteSpace(aiResponse.SuggestedNextStep)
                ? aiResponse.SuggestedNextStep.Trim()
                : $"Revise o conceito '{input.ConceptTitle}' e valide cada etapa da resolução.";

            var formattedFeedback =
                $"Pontos fortes: {string.Join(" ", strengths)}\n" +
                $"Lacuna conceitual: {conceptualGap}\n" +
                $"Próxima dica: {nextHint}";

            return new OcrDiagnosticResult(
                masteryStatus,
                strengths,
                conceptualGap,
                nextHint,
                formattedFeedback);
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
        {
            _logger?.LogWarning(
                ex,
                "AiOrchestration OCR diagnostic failed; falling back to local evaluator.");
            return Evaluate(input);
        }
    }

    public static (string ImageBase64, string MimeType) ParseBase64Image(string raw)
    {
        var trimmed = raw.Trim();
        if (trimmed.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
        {
            var commaIndex = trimmed.IndexOf(',');
            if (commaIndex > 0)
            {
                var header = trimmed[5..commaIndex];
                var semicolonIndex = header.IndexOf(';');
                var mimeType = semicolonIndex >= 0 ? header[..semicolonIndex] : header;
                var base64Data = trimmed[(commaIndex + 1)..];
                return (base64Data, string.IsNullOrWhiteSpace(mimeType) ? "image/png" : mimeType);
            }
        }

        return (trimmed, "image/png");
    }

    private sealed record AiOcrDiagnosticInferenceRequest(
        string ImageBase64,
        string MimeType,
        string? ExerciseContext,
        string? ExpectedAnswer);

    private sealed record AiOcrDiagnosticInferenceResponse(
        string? ExtractedText,
        bool IsCorrect,
        string? DiagnosticSummary,
        IReadOnlyList<string>? DetectedErrors,
        string? SuggestedNextStep,
        string? Provider);
    public OcrDiagnosticResult Evaluate(OcrDiagnosticInput input)
    {
        var answerText = input.StudentAnswerText?.Trim() ?? string.Empty;
        var hasText = !string.IsNullOrWhiteSpace(answerText);
        var hasImage = !string.IsNullOrWhiteSpace(input.OcrImageBase64);

        if (!hasText && !hasImage)
        {
            const string emptyGap = "Nenhuma resolução em texto ou imagem manuscrita foi enviada para diagnóstico.";
            const string emptyHint = "Escreva os passos principais da sua resolução ou anexe uma foto legível do caderno.";
            return new OcrDiagnosticResult(
                "PENDING",
                ["Exercício registrado e pronto para sua primeira tentativa."],
                emptyGap,
                emptyHint,
                $"Pontos fortes: Exercício registrado.\nLacuna conceitual: {emptyGap}\nPróxima dica: {emptyHint}");
        }

        var expectedSteps = input.ExpectedKeySteps
            .Split(['\n', ';', ','], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(step => step.Length >= 3)
            .ToList();

        var matchedSteps = new List<string>();
        var missingSteps = new List<string>();

        foreach (var step in expectedSteps)
        {
            if (hasText && answerText.Contains(step, StringComparison.OrdinalIgnoreCase))
            {
                matchedSteps.Add(step);
            }
            else
            {
                missingSteps.Add(step);
            }
        }

        var strengths = new List<string>();
        if (hasImage)
        {
            strengths.Add("Imagem manuscrita recebida para leitura OCR multimodal.");
        }

        if (matchedSteps.Count > 0)
        {
            strengths.Add($"Passos-chave identificados corretamente: {string.Join(", ", matchedSteps)}.");
        }
        else if (hasText)
        {
            strengths.Add($"Tentativa estruturada registrada para o conceito '{input.ConceptTitle}'.");
        }

        string masteryStatus;
        string conceptualGap;
        string nextHint;

        if (expectedSteps.Count > 0)
        {
            var coverage = (double)matchedSteps.Count / expectedSteps.Count;
            if (coverage >= 0.7)
            {
                masteryStatus = "MASTERED";
                conceptualGap = missingSteps.Count == 0
                    ? "Nenhuma lacuna conceitual crítica detectada nos passos esperados."
                    : $"Pequeno detalhe a refinar: {string.Join(", ", missingSteps)}.";
                nextHint = "Excelente domínio! Tente resolver um exercício variando os parâmetros iniciais para consolidar.";
            }
            else
            {
                masteryStatus = "PARTIAL";
                conceptualGap = $"Ainda faltam passos essenciais em '{input.ConceptTitle}': {string.Join(", ", missingSteps.Take(3))}.";
                nextHint = $"Revise o passo '{missingSteps[0]}' e conecte-o explicitamente à sua resolução.";
            }
        }
        else if (hasText && answerText.Length >= 80)
        {
            masteryStatus = "MASTERED";
            conceptualGap = "Nenhuma lacuna crítica detectada na explicação apresentada.";
            nextHint = "Bom trabalho! Valide as unidades, sinais ou casos de contorno para fixar o conceito.";
        }
        else
        {
            masteryStatus = "PARTIAL";
            conceptualGap = hasImage && !hasText
                ? "A imagem manuscrita foi recebida em modo offline/determinístico; adicione um resumo textual dos passos para confirmação completa."
                : "A resolução está curta e pode omitir justificativas intermediárias importantes.";
            nextHint = $"Detalhe cada etapa usada em '{input.ConceptTitle}' explicando o porquê de cada transformação.";
        }

        var formattedFeedback =
            $"Pontos fortes: {string.Join(" ", strengths)}\n" +
            $"Lacuna conceitual: {conceptualGap}\n" +
            $"Próxima dica: {nextHint}";

        return new OcrDiagnosticResult(
            masteryStatus,
            strengths,
            conceptualGap,
            nextHint,
            formattedFeedback);
    }
}
