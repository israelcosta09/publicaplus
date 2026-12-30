using PublicaPlus.StudyNotebook.Service.Semantic.OcrDiagnostic.Models;

namespace PublicaPlus.StudyNotebook.Service.Semantic.OcrDiagnostic;

public sealed class OcrDiagnosticEvaluator
{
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
