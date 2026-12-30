using System.Text.Json;
using PublicaPlus.AiOrchestration.Service.Semantic.Gemini;
using PublicaPlus.AiOrchestration.Service.Semantic.Orchestration.Models;

namespace PublicaPlus.AiOrchestration.Service.Semantic.Orchestration;

public sealed class AiOrchestrator(
    GeminiClient geminiClient,
    DeterministicFallbackGenerator fallbackGenerator,
    ILogger<AiOrchestrator> logger)
{
    public const string GeminiProviderName = "gemini";

    public static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public async Task<FeynmanInferenceResponse> EvaluateFeynmanAsync(
        FeynmanInferenceRequest request,
        CancellationToken cancellationToken = default)
    {
        var systemInstruction = """
            Você é um tutor universitário brasileiro especialista no Método Feynman.
            Avalie a explicação do estudante em português do Brasil (pt-BR) e responda EXCLUSIVAMENTE com um JSON válido no formato:
            {
              "score": 0 a 100 (inteiro),
              "summary": "resumo objetivo em pt-BR",
              "strengths": ["ponto forte 1", "ponto forte 2"],
              "gaps": ["lacuna ou ponto de melhoria 1"],
              "nextPrompt": "próxima pergunta socrática em pt-BR para aprofundar o entendimento"
            }
            """;

        var userPrompt = $"""
            Conceito: {request.ConceptTitle}
            Descrição do conceito: {request.ConceptDescription ?? "Não informada"}
            Contexto de referência: {request.ReferenceContext ?? "Não informado"}
            Explicação do estudante:
            {request.StudentExplanation}
            """;

        var rawJson = await geminiClient.GenerateJsonAsync(systemInstruction, userPrompt, cancellationToken);
        if (string.IsNullOrWhiteSpace(rawJson))
        {
            return fallbackGenerator.BuildFeynmanFallback(request);
        }

        try
        {
            var parsed = JsonSerializer.Deserialize<FeynmanInferenceResponse>(rawJson, JsonOptions);
            if (parsed is null || string.IsNullOrWhiteSpace(parsed.Summary))
            {
                return fallbackGenerator.BuildFeynmanFallback(request);
            }

            return parsed with
            {
                Score = Math.Clamp(parsed.Score, 0, 100),
                Strengths = parsed.Strengths ?? [],
                Gaps = parsed.Gaps ?? [],
                Provider = GeminiProviderName
            };
        }
        catch (JsonException ex)
        {
            logger.LogWarning(ex, "Failed to deserialize Gemini Feynman response. Using deterministic fallback.");
            return fallbackGenerator.BuildFeynmanFallback(request);
        }
    }

    public async Task<OcrDiagnosticInferenceResponse> DiagnoseOcrAsync(
        OcrDiagnosticInferenceRequest request,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.ImageBase64))
        {
            return fallbackGenerator.BuildOcrFallback(request);
        }

        var systemInstruction = """
            Você é um assistente pedagógico especialista em OCR e diagnóstico de resoluções manuscritas de estudantes universitários brasileiros.
            Analise a imagem enviada e responda EXCLUSIVAMENTE com um JSON válido em português do Brasil (pt-BR) no formato:
            {
              "extractedText": "transcrição fiel do conteúdo manuscrito",
              "isCorrect": true ou false,
              "diagnosticSummary": "diagnóstico claro em pt-BR sobre o raciocínio apresentado",
              "detectedErrors": ["erro específico 1", "erro específico 2"],
              "suggestedNextStep": "próximo passo recomendado para o estudante em pt-BR"
            }
            """;

        var userPrompt = $"""
            Contexto do exercício: {request.ExerciseContext ?? "Não informado"}
            Resposta esperada (se disponível): {request.ExpectedAnswer ?? "Não informada"}
            Faça a transcrição OCR da imagem e forneça o diagnóstico pedagógico.
            """;

        var rawJson = await geminiClient.GenerateJsonWithImageAsync(
            systemInstruction,
            userPrompt,
            request.ImageBase64,
            request.MimeType,
            cancellationToken);

        if (string.IsNullOrWhiteSpace(rawJson))
        {
            return fallbackGenerator.BuildOcrFallback(request);
        }

        try
        {
            var parsed = JsonSerializer.Deserialize<OcrDiagnosticInferenceResponse>(rawJson, JsonOptions);
            if (parsed is null || string.IsNullOrWhiteSpace(parsed.DiagnosticSummary))
            {
                return fallbackGenerator.BuildOcrFallback(request);
            }

            return parsed with
            {
                ExtractedText = parsed.ExtractedText ?? string.Empty,
                DetectedErrors = parsed.DetectedErrors ?? [],
                SuggestedNextStep = parsed.SuggestedNextStep ?? string.Empty,
                Provider = GeminiProviderName
            };
        }
        catch (JsonException ex)
        {
            logger.LogWarning(ex, "Failed to deserialize Gemini OCR diagnostic response. Using deterministic fallback.");
            return fallbackGenerator.BuildOcrFallback(request);
        }
    }

    public async Task<ConceptExtractionInferenceResponse> ExtractConceptsAsync(
        ConceptExtractionInferenceRequest request,
        CancellationToken cancellationToken = default)
    {
        var maxConcepts = Math.Clamp(request.MaxConcepts, 1, 20);

        var systemInstruction = """
            Você é um especialista em curadoria acadêmica universitária brasileira.
            Extraia os principais conceitos de aprendizagem do texto fornecido em português do Brasil (pt-BR) e responda EXCLUSIVAMENTE com um JSON válido no formato:
            {
              "concepts": [
                {
                  "title": "Nome conciso do conceito",
                  "summary": "Resumo pedagógico claro em pt-BR",
                  "difficulty": "BEGINNER" | "INTERMEDIATE" | "ADVANCED",
                  "prerequisites": ["pré-requisito 1"]
                }
              ]
            }
            """;

        var userPrompt = $"""
            Disciplina / Assunto: {request.SubjectHint ?? "Não informado"}
            Quantidade máxima de conceitos: {maxConcepts}
            Texto-fonte:
            {request.SourceText}
            """;

        var rawJson = await geminiClient.GenerateJsonAsync(systemInstruction, userPrompt, cancellationToken);
        if (string.IsNullOrWhiteSpace(rawJson))
        {
            return fallbackGenerator.BuildConceptExtractionFallback(request);
        }

        try
        {
            var parsed = JsonSerializer.Deserialize<ConceptExtractionInferenceResponse>(rawJson, JsonOptions);
            if (parsed is null || parsed.Concepts is null || parsed.Concepts.Count == 0)
            {
                return fallbackGenerator.BuildConceptExtractionFallback(request);
            }

            var normalizedConcepts = parsed.Concepts
                .Where(c => !string.IsNullOrWhiteSpace(c.Title))
                .Take(maxConcepts)
                .Select(c => c with
                {
                    Summary = string.IsNullOrWhiteSpace(c.Summary) ? c.Title : c.Summary,
                    Difficulty = string.IsNullOrWhiteSpace(c.Difficulty) ? "INTERMEDIATE" : c.Difficulty.Trim().ToUpperInvariant(),
                    Prerequisites = c.Prerequisites ?? []
                })
                .ToList();

            if (normalizedConcepts.Count == 0)
            {
                return fallbackGenerator.BuildConceptExtractionFallback(request);
            }

            return new ConceptExtractionInferenceResponse(
                Concepts: normalizedConcepts,
                Provider: GeminiProviderName);
        }
        catch (JsonException ex)
        {
            logger.LogWarning(ex, "Failed to deserialize Gemini concept extraction response. Using deterministic fallback.");
            return fallbackGenerator.BuildConceptExtractionFallback(request);
        }
    }
}
