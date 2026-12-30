using PublicaPlus.AiOrchestration.Service.Semantic.Orchestration.Models;

namespace PublicaPlus.AiOrchestration.Service.Semantic.Orchestration;

public sealed class DeterministicFallbackGenerator
{
    public const string ProviderName = "deterministic-fallback";

    public FeynmanInferenceResponse BuildFeynmanFallback(FeynmanInferenceRequest request)
    {
        var explanation = request.StudentExplanation?.Trim() ?? string.Empty;
        var wordCount = explanation
            .Split([' ', '\t', '\r', '\n'], StringSplitOptions.RemoveEmptyEntries)
            .Length;

        var score = wordCount switch
        {
            < 10 => 40,
            < 25 => 65,
            < 60 => 80,
            _ => 88
        };

        var strengths = new List<string>
        {
            $"Você iniciou a explicação do conceito \"{request.ConceptTitle}\" com suas próprias palavras."
        };

        if (wordCount >= 25)
        {
            strengths.Add("A explicação apresenta bom desenvolvimento e encadeamento inicial das ideias.");
        }

        var gaps = new List<string>();
        if (wordCount < 25)
        {
            gaps.Add("A explicação está curta; aprofunde os passos intermediários e dê um exemplo prático.");
        }
        else
        {
            gaps.Add("Inclua um contraexemplo ou caso limite para demonstrar domínio completo do conceito.");
        }

        var summary = score >= 80
            ? $"Boa explicação de \"{request.ConceptTitle}\". O raciocínio está claro e bem estruturado."
            : $"Explicação inicial válida para \"{request.ConceptTitle}\", mas ainda há pontos para aprofundar.";

        var nextPrompt = $"Como você explicaria \"{request.ConceptTitle}\" usando um exemplo do cotidiano para alguém que nunca estudou o tema?";

        return new FeynmanInferenceResponse(
            Score: score,
            Summary: summary,
            Strengths: strengths,
            Gaps: gaps,
            NextPrompt: nextPrompt,
            Provider: ProviderName);
    }

    public OcrDiagnosticInferenceResponse BuildOcrFallback(OcrDiagnosticInferenceRequest request)
    {
        var hasImage = !string.IsNullOrWhiteSpace(request.ImageBase64);
        var contextNote = string.IsNullOrWhiteSpace(request.ExerciseContext)
            ? "o exercício enviado"
            : $"o exercício \"{request.ExerciseContext.Trim()}\"";

        var extractedText = hasImage
            ? "Transcrição indisponível no modo determinístico local (imagem recebida com sucesso)."
            : "Nenhuma imagem válida foi fornecida para transcrição.";

        var detectedErrors = hasImage
            ? new[] { "Análise visual detalhada requer o provedor de IA ativo para inspecionar a caligrafia e os passos algébricos." }
            : new[] { "Imagem ausente ou vazia na requisição de diagnóstico OCR." };

        return new OcrDiagnosticInferenceResponse(
            ExtractedText: extractedText,
            IsCorrect: false,
            DiagnosticSummary: $"Diagnóstico preliminar para {contextNote} gerado em modo de contingência local.",
            DetectedErrors: detectedErrors,
            SuggestedNextStep: "Revise cada passagem da resolução e tente novamente quando o provedor Gemini estiver configurado.",
            Provider: ProviderName);
    }

    public ConceptExtractionInferenceResponse BuildConceptExtractionFallback(ConceptExtractionInferenceRequest request)
    {
        var maxConcepts = Math.Clamp(request.MaxConcepts, 1, 20);
        var lines = (request.SourceText ?? string.Empty)
            .Split(['\r', '\n', ';'], StringSplitOptions.RemoveEmptyEntries)
            .Select(line => line.Trim().TrimStart('-', '*', '•', '0', '1', '2', '3', '4', '5', '6', '7', '8', '9', '.', ')').Trim())
            .Where(line => line.Length >= 4)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Take(maxConcepts)
            .ToList();

        var concepts = new List<ExtractedConceptItem>();

        foreach (var line in lines)
        {
            var title = line.Length > 80 ? line[..80].TrimEnd() : line;
            var subjectSuffix = string.IsNullOrWhiteSpace(request.SubjectHint)
                ? string.Empty
                : $" no contexto de {request.SubjectHint.Trim()}";

            concepts.Add(new ExtractedConceptItem(
                Title: title,
                Summary: $"Conceito extraído da ementa: {title}{subjectSuffix}.",
                Difficulty: "INTERMEDIATE",
                Prerequisites: []));
        }

        if (concepts.Count == 0)
        {
            var fallbackTitle = string.IsNullOrWhiteSpace(request.SubjectHint)
                ? "Conceito Fundamental da Disciplina"
                : $"Fundamentos de {request.SubjectHint.Trim()}";

            concepts.Add(new ExtractedConceptItem(
                Title: fallbackTitle,
                Summary: "Conceito inicial gerado automaticamente a partir do material enviado.",
                Difficulty: "BEGINNER",
                Prerequisites: []));
        }

        return new ConceptExtractionInferenceResponse(
            Concepts: concepts,
            Provider: ProviderName);
    }

    public VideoRecommendationInferenceResponse BuildVideoRecommendationFallback(
        VideoRecommendationInferenceRequest request)
    {
        var course = request.CourseCode.Trim().ToUpperInvariant();
        var concept = request.ConceptTitle.Trim();

        return course switch
        {
            "FVV" or "BCN0407-15" => new VideoRecommendationInferenceResponse(
                Title: $"UFABC / Exatas — {concept} (Aula Completa)",
                VideoUrl: "https://www.youtube.com/watch?v=TrcCbdWwCBc",
                StartSeconds: 185,
                Provider: ProviderName),
            "GA" or "BCN0404-15" => new VideoRecommendationInferenceResponse(
                Title: $"Geometria Analítica — {concept}",
                VideoUrl: "https://www.youtube.com/watch?v=fNk_zzaMoSs",
                StartSeconds: 120,
                Provider: ProviderName),
            "FEMEC" or "BCJ0204-15" => new VideoRecommendationInferenceResponse(
                Title: $"Fenômenos Mecânicos — {concept}",
                VideoUrl: "https://www.youtube.com/watch?v=kKKM8Y-u7ds",
                StartSeconds: 95,
                Provider: ProviderName),
            _ => new VideoRecommendationInferenceResponse(
                Title: $"{course} — {concept} (Explicação Guiada)",
                VideoUrl: "https://www.youtube.com/watch?v=kjBOesZCoqc",
                StartSeconds: 140,
                Provider: ProviderName)
        };
    }

    public ExerciseGenerationInferenceResponse BuildExerciseGenerationFallback(
        ExerciseGenerationInferenceRequest request)
    {
        var course = request.CourseCode.Trim().ToUpperInvariant();
        var concept = request.ConceptTitle.Trim();
        var count = Math.Clamp(request.MaxExercises <= 0 ? 3 : request.MaxExercises, 1, 5);

        var items = new List<GeneratedExerciseItem>
        {
            new(
                Prompt: $"[{course}] Defina formalmente {concept} e apresente um exemplo prático aplicado à engenharia ou ciências exatas.",
                ExpectedKeySteps: $"1. Definir {concept} com notação matemática correta.\n2. Identificar hipóteses e domínio.\n3. Resolver um exemplo numérico passo a passo."),
            new(
                Prompt: $"[{course}] Resolva um problema típico de prova da UFABC envolvendo {concept}, explicitando cada passagem algébrica.",
                ExpectedKeySteps: $"1. Modelar o enunciado usando {concept}.\n2. Aplicar a regra/teorema principal.\n3. Verificar a consistência dimensional ou geométrica do resultado."),
            new(
                Prompt: $"[{course}] Identifique um erro conceitual comum ao aplicar {concept} e demonstre a forma correta de evitá-lo.",
                ExpectedKeySteps: $"1. Apontar a hipótese violada no erro comum.\n2. Mostrar contraexemplo ou correção.\n3. Concluir com a condição correta de aplicação.")
        };

        return new ExerciseGenerationInferenceResponse(
            Exercises: items.Take(count).ToList(),
            Provider: ProviderName);
    }
}
