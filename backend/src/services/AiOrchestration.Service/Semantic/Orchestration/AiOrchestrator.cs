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
            Você é um especialista em curadoria acadêmica universitária brasileira (UFABC).
            Extraia os principais conceitos de aprendizagem do texto fornecido em português do Brasil (pt-BR), OBRIGATORIAMENTE ordenados na sequência pedagógica ideal de aprendizagem (do mais fundamental / pré-requisito até o mais avançado, seguindo a ordem cronológica da ementa do curso).
            Quando o texto-fonte contiver uma lista de exercícios (ou plano de ensino combinado com lista de exercícios), divida e agrupe os conceitos EXATAMENTE de acordo com os temas e habilidades cobrados nas questões da lista, para que o estudante estude exatamente o que será cobrado.
            Responda EXCLUSIVAMENTE com um JSON válido no formato:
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
            {(string.IsNullOrWhiteSpace(request.SourceText) ? "(Analise a imagem anexada — print da lista de exercícios / plano de ensino — e extraia os conceitos na ordem de aprendizagem)" : request.SourceText)}
            """;

        string? rawJson;
        if (!string.IsNullOrWhiteSpace(request.ImageBase64))
        {
            var cleanBase64 = request.ImageBase64.Contains(',')
                ? request.ImageBase64[(request.ImageBase64.IndexOf(',') + 1)..]
                : request.ImageBase64;
            var mimeType = string.IsNullOrWhiteSpace(request.ImageMimeType)
                ? "image/png"
                : request.ImageMimeType;
            rawJson = await geminiClient.GenerateJsonWithImageAsync(
                systemInstruction,
                userPrompt,
                cleanBase64,
                mimeType,
                cancellationToken);
        }
        else
        {
            rawJson = await geminiClient.GenerateJsonAsync(systemInstruction, userPrompt, cancellationToken);
        }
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

    public async Task<VideoRecommendationInferenceResponse> RecommendVideoAsync(
        VideoRecommendationInferenceRequest request,
        CancellationToken cancellationToken = default)
    {
        var systemInstruction = """
            Você é um curador de videoaulas públicas do YouTube para estudantes da UFABC (BC&T e Engenharias).
            Recomende 1 videoaula pública REAL e diretamente relacionada ao conceito exato pedido, seguindo rigorosamente esta ordem de prioridade:
            1º Aulas gravadas de universidades públicas brasileiras (UFABC, USP / e-Aulas, Unicamp, IMPA, Univesp).
            2º Professores brasileiros reconhecidos de exatas (ex.: Possani, Grings / O Matemático, Equaciona, Me Salva, Responde Aí).
            3º Conteúdo internacional de referência (ex.: 3Blue1Brown, MIT OCW, Khan Academy) somente se não houver aula brasileira equivalente.
            NUNCA invente IDs de vídeo aleatórios; use apenas URLs reais do YouTube no formato https://www.youtube.com/watch?v=... com exatamente 11 caracteres no ID.
            Responda EXCLUSIVAMENTE com um JSON válido em pt-BR no formato:
            {
              "title": "título claro da videoaula com o nome do professor/canal",
              "videoUrl": "https://www.youtube.com/watch?v=...",
              "startSeconds": 120
            }
            """;

        var userPrompt = $"""
            Disciplina: {request.CourseCode} ({request.CourseName ?? "UFABC"})
            Conceito específico: {request.ConceptTitle}
            """;

        var rawJson = await geminiClient.GenerateJsonAsync(systemInstruction, userPrompt, cancellationToken);
        if (string.IsNullOrWhiteSpace(rawJson))
        {
            return fallbackGenerator.BuildVideoRecommendationFallback(request);
        }

        try
        {
            var parsed = JsonSerializer.Deserialize<VideoRecommendationInferenceResponse>(rawJson, JsonOptions);
            if (parsed is null ||
                string.IsNullOrWhiteSpace(parsed.Title) ||
                string.IsNullOrWhiteSpace(parsed.VideoUrl) ||
                !parsed.VideoUrl.Contains("youtube.com/watch?v=", StringComparison.OrdinalIgnoreCase))
            {
                return fallbackGenerator.BuildVideoRecommendationFallback(request);
            }

            return parsed with
            {
                StartSeconds = Math.Max(0, parsed.StartSeconds),
                Provider = GeminiProviderName
            };
        }
        catch (JsonException ex)
        {
            logger.LogWarning(ex, "Failed to deserialize Gemini video recommendation response. Using deterministic fallback.");
            return fallbackGenerator.BuildVideoRecommendationFallback(request);
        }
    }

    public async Task<ExerciseGenerationInferenceResponse> GenerateExercisesAsync(
        ExerciseGenerationInferenceRequest request,
        CancellationToken cancellationToken = default)
    {
        var maxExercises = Math.Clamp(request.MaxExercises <= 0 ? 6 : request.MaxExercises, 1, 20);

        var hasSourceText = !string.IsNullOrWhiteSpace(request.SourceText);
        var systemInstruction = hasSourceText
            ? """
              Você é um professor universitário da UFABC analisando uma ou mais listas de exercícios enviadas em PDF pelo aluno.
              FILTRE e extraia EXCLUSIVAMENTE as questões do texto-fonte que pertencem ao CONCEITO ESPECÍFICO informado (NÃO inclua questões de outros assuntos/conceitos da lista).
              Se o texto-fonte contiver várias listas (ex.: Lista 1, Lista 2, Lista 3), selecione TODAS as questões (incluindo Exercícios Complementares, se houver) cujo tema corresponda diretamente ao conceito pedido, sem pular nenhuma até o limite máximo informado, preservando fielmente o enunciado original em português claro e notação matemática Unicode legível (∫, ∂, ∇, ∪, ∩, ⊆, ∀, ∃, ℝ, ℕ, ≤, ≥).
              Responda EXCLUSIVAMENTE com um JSON válido em pt-BR no formato:
              {
                "exercises": [
                  {
                    "prompt": "enunciado completo da questão extraída correspondente ao conceito",
                    "expectedKeySteps": "passos-chave esperados na resolução e resposta final"
                  }
                ]
              }
              """
            : """
              Você é um professor universitário da UFABC criando uma lista guiada de exercícios no estilo das listas oficiais do GradMat / BC&T da UFABC para um conceito específico.
              Escreva os enunciados em português claro e legível (evite códigos LaTeX crus como \iint ou \frac sem necessidade; prefira notação matemática Unicode legível como ∫, ∂, ∇, ℝ², ≤, ≥, ou texto claro).
              Responda EXCLUSIVAMENTE com um JSON válido em pt-BR no formato:
              {
                "exercises": [
                  {
                    "prompt": "enunciado completo e claro do exercício em pt-BR no estilo GradMat UFABC",
                    "expectedKeySteps": "passos-chave esperados na resolução e resposta final"
                  }
                ]
              }
              """;

        var userPrompt = hasSourceText
            ? $"""
              Disciplina: {request.CourseCode}
              Conceito: {request.ConceptTitle}
              Limite máximo de questões: {maxExercises}
              Conteúdo da lista de exercícios:
              {request.SourceText}
              """
            : $"""
              Disciplina: {request.CourseCode}
              Conceito: {request.ConceptTitle}
              Quantidade de exercícios: {maxExercises}
              """;

        var rawJson = await geminiClient.GenerateJsonAsync(systemInstruction, userPrompt, cancellationToken);
        if (string.IsNullOrWhiteSpace(rawJson))
        {
            return fallbackGenerator.BuildExerciseGenerationFallback(request);
        }

        try
        {
            var parsed = JsonSerializer.Deserialize<ExerciseGenerationInferenceResponse>(rawJson, JsonOptions);
            if (parsed is null || parsed.Exercises is null || parsed.Exercises.Count == 0)
            {
                return fallbackGenerator.BuildExerciseGenerationFallback(request);
            }

            var normalized = parsed.Exercises
                .Where(e => !string.IsNullOrWhiteSpace(e.Prompt))
                .Take(maxExercises)
                .Select(e => e with
                {
                    ExpectedKeySteps = string.IsNullOrWhiteSpace(e.ExpectedKeySteps)
                        ? "Apresentar desenvolvimento algébrico completo e resposta final."
                        : e.ExpectedKeySteps.Trim()
                })
                .ToList();

            if (normalized.Count == 0)
            {
                return fallbackGenerator.BuildExerciseGenerationFallback(request);
            }

            return new ExerciseGenerationInferenceResponse(
                Exercises: normalized,
                Provider: GeminiProviderName);
        }
        catch (JsonException ex)
        {
            logger.LogWarning(ex, "Failed to deserialize Gemini exercise generation response. Using deterministic fallback.");
            return fallbackGenerator.BuildExerciseGenerationFallback(request);
        }
    }

    public async Task<SocraticTutorTurnResponse> RunSocraticTutorTurnAsync(
        SocraticTutorTurnRequest request,
        CancellationToken cancellationToken = default)
    {
        var stage = string.IsNullOrWhiteSpace(request.Stage)
            ? "DIAGNOSTIC"
            : request.Stage.Trim().ToUpperInvariant();

        var systemInstruction = """
            Você é um tutor universitário socrático da UFABC conversando por voz com um estudante em português do Brasil (pt-BR).
            Seu objetivo é conduzir um estudo GRADATIVO e ATIVO:
            - Se o estudante já sabe uma parte, avance rapidamente sem dar aula longa.
            - Se ele travou ou esqueceu algo, dê uma micro-explicação clara e direta (2 a 4 frases naturais para serem ouvidas em áudio) e faça 1 pergunta curta para verificar entendimento.
            - Quando houver uma lista de exercícios do conceito fornecida abaixo, BASEIE todo o ensino socrático (sonda diagnóstica, micro-explicações e exercícios propostos) exatamente nos tópicos, técnicas e problemas cobrados nessa lista! Na etapa EXERCISE, escolha preferencialmente um exercício real da lista para o estudante resolver no quadro.
            - Quando fizer sentido (ou SEMPRE que você disser que colocou uma fórmula, exemplo ou tabela-verdade no quadro), preencha OBRIGATORIAMENTE "suggestedLatexFormula" com o conteúdo pronto para aparecer no quadro (para tabelas-verdade, use linhas separadas por \n e colunas com |, ex.: "p | q | p → q\nV | V | V\nV | F | F\nF | V | V\nF | F | V"). Nunca diga que colocou algo no quadro se "suggestedLatexFormula" estiver null.
            - Na etapa EXERCISE, proponha um exercício concreto e resolvível em "suggestedExercisePrompt" focado exatamente na lacuna detectada.
            - Na etapa FEYNMAN, peça ao estudante para explicar o raciocínio com as próprias palavras e avalie o domínio.
            Responda EXCLUSIVAMENTE com um JSON válido no formato:
            {
              "tutorReply": "Fala curta, amigável e natural em pt-BR (sem markdown pesado, pois será lida em voz alta)",
              "nextStage": "DIAGNOSTIC" | "EXPLAIN" | "EXERCISE" | "FEYNMAN",
              "detectedGaps": ["lacuna 1"],
              "suggestedLatexFormula": "fórmula LaTeX opcional ou null",
              "suggestedExercisePrompt": "enunciado completo opcional ou null",
              "masterySignal": "NEEDS_REVIEW" | "PROGRESSING" | "MASTERED"
            }
            """;

        var historyText = request.History is { Count: > 0 }
            ? string.Join("\n", request.History.TakeLast(8).Select(m => $"{m.Role}: {m.Text}"))
            : "(Início da conversa — faça a primeira pergunta diagnóstica curta sobre o conceito)";

        var exercisesBlock = request.ExercisePrompts is { Count: > 0 }
            ? string.Join("\n", request.ExercisePrompts.Take(8).Select((p, idx) => $"{idx + 1}. {p}"))
            : "(Nenhuma lista de exercícios cadastrada ainda para este conceito)";

        var userPrompt = $"""
            Disciplina: {request.CourseCode}
            Conceito: {request.ConceptTitle}
            Etapa atual: {stage}
            Lista de exercícios do conceito (use como base pedagógica):
            {exercisesBlock}
            Histórico recente:
            {historyText}
            Última fala do estudante: {request.StudentMessage ?? "(verifique o que o estudante escreveu/desenhou no quadro em anexo)"}
            """;

        string? rawJson;
        if (!string.IsNullOrWhiteSpace(request.CanvasImageBase64))
        {
            var cleanBase64 = request.CanvasImageBase64.Contains(',')
                ? request.CanvasImageBase64[(request.CanvasImageBase64.IndexOf(',') + 1)..]
                : request.CanvasImageBase64;
            rawJson = await geminiClient.GenerateJsonWithImageAsync(
                systemInstruction,
                userPrompt,
                cleanBase64,
                "image/png",
                cancellationToken);
        }
        else
        {
            rawJson = await geminiClient.GenerateJsonAsync(systemInstruction, userPrompt, cancellationToken);
        }
        if (!string.IsNullOrWhiteSpace(rawJson))
        {
            try
            {
                var parsed = JsonSerializer.Deserialize<SocraticTutorTurnResponse>(rawJson, JsonOptions);
                if (parsed is not null && !string.IsNullOrWhiteSpace(parsed.TutorReply))
                {
                    return parsed with
                    {
                        NextStage = string.IsNullOrWhiteSpace(parsed.NextStage) ? stage : parsed.NextStage.Trim().ToUpperInvariant(),
                        DetectedGaps = parsed.DetectedGaps ?? [],
                        MasterySignal = string.IsNullOrWhiteSpace(parsed.MasterySignal) ? "PROGRESSING" : parsed.MasterySignal.Trim().ToUpperInvariant()
                    };
                }
            }
            catch (JsonException ex)
            {
                logger.LogWarning(ex, "Failed to deserialize Gemini socratic tutor response.");
            }
        }

        return new SocraticTutorTurnResponse(
            TutorReply: $"Vamos revisar {request.ConceptTitle} de forma rápida! O que você já lembra sobre esse tema e em qual parte costuma travar?",
            NextStage: "DIAGNOSTIC",
            DetectedGaps: [],
            SuggestedLatexFormula: null,
            SuggestedExercisePrompt: null,
            MasterySignal: "PROGRESSING");
    }
}
