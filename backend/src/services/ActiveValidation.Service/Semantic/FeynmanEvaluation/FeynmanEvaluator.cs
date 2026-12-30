using PublicaPlus.ActiveValidation.Service.Domain.Feynman;
using PublicaPlus.ActiveValidation.Service.Semantic.FeynmanEvaluation.Models;

namespace PublicaPlus.ActiveValidation.Service.Semantic.FeynmanEvaluation;

public sealed class FeynmanEvaluator
{
    private static readonly string[] CausalConnectors =
    [
        "porque", "portanto", "logo", "assim", "ou seja", "significa",
        "pois", "então", "consequentemente", "dessa forma", "isto é", "devido"
    ];

    private static readonly string[] ExampleMarkers =
    [
        "por exemplo", "como se fosse", "analogia", "imagine", "na prática",
        "suponha", "pense em", "parecido com", "semelhante a", "caso prático"
    ];

    private static readonly string[] StructureMarkers =
    [
        "primeiro", "segundo", "além disso", "em resumo", "por outro lado",
        "enquanto", "diferente de", "ao contrário", "passo", "etapa"
    ];

    public FeynmanEvaluationResult Evaluate(string conceptTitle, string studentExplanation)
    {
        var normalizedExplanation = studentExplanation.Trim();
        var lowerExplanation = normalizedExplanation.ToLowerInvariant();
        var words = normalizedExplanation
            .Split([' ', '\n', '\r', '\t'], StringSplitOptions.RemoveEmptyEntries);
        var wordCount = words.Length;

        var sentences = normalizedExplanation
            .Split(['.', '!', '?'], StringSplitOptions.RemoveEmptyEntries)
            .Where(s => s.Trim().Length > 3)
            .ToArray();
        var sentenceCount = sentences.Length;

        var conceptTerms = conceptTitle
            .ToLowerInvariant()
            .Split([' ', '-', '_', '/', ',', ':', ';', '(', ')'], StringSplitOptions.RemoveEmptyEntries)
            .Where(t => t.Length >= 4)
            .Distinct()
            .ToArray();

        var matchedConceptTerms = conceptTerms.Count(t => lowerExplanation.Contains(t, StringComparison.Ordinal));
        var hasCausalConnectors = CausalConnectors.Any(c => lowerExplanation.Contains(c, StringComparison.Ordinal));
        var hasExamplesOrAnalogies = ExampleMarkers.Any(m => lowerExplanation.Contains(m, StringComparison.Ordinal));
        var hasStructuredFlow = StructureMarkers.Any(m => lowerExplanation.Contains(m, StringComparison.Ordinal)) || sentenceCount >= 3;

        var score = 15;

        // Depth and completeness based on word count
        score += wordCount switch
        {
            >= 90 => 30,
            >= 55 => 24,
            >= 30 => 16,
            >= 15 => 8,
            _ => 2
        };

        // Concept alignment
        if (conceptTerms.Length > 0)
        {
            var coverageRatio = (double)matchedConceptTerms / conceptTerms.Length;
            score += (int)Math.Round(coverageRatio * 15);
        }
        else
        {
            score += 10;
        }

        // Explanatory reasoning
        if (hasCausalConnectors)
        {
            score += 15;
        }

        // Examples or analogies (core Feynman technique signal)
        if (hasExamplesOrAnalogies)
        {
            score += 15;
        }

        // Clarity and organization across multiple sentences
        if (hasStructuredFlow)
        {
            score += 10;
        }

        var clarityScore = Math.Clamp(score, 0, 100);
        var mastery = MasteryLevel.FromClarityScore(clarityScore);

        var strengths = new List<string>();
        var gaps = new List<string>();

        if (wordCount >= 40)
        {
            strengths.Add("boa profundidade na exposição da ideia");
        }
        else
        {
            gaps.Add("desenvolver mais o raciocínio com suas próprias palavras");
        }

        if (hasCausalConnectors)
        {
            strengths.Add("uso de conexões lógicas de causa e consequência");
        }
        else
        {
            gaps.Add("explicitar o 'porquê' e a relação de causa e efeito entre os elementos");
        }

        if (hasExamplesOrAnalogies)
        {
            strengths.Add("uso de exemplos ou analogias para tornar o conceito concreto");
        }
        else
        {
            gaps.Add("incluir um exemplo prático ou analogia simples do cotidiano");
        }

        if (hasStructuredFlow)
        {
            strengths.Add("organização clara em frases encadeadas");
        }
        else
        {
            gaps.Add("estruturar a explicação em passos ou frases mais claras");
        }

        var strengthsText = strengths.Count > 0
            ? $"Pontos fortes: {string.Join("; ", strengths)}."
            : "Pontos fortes: iniciativa de explicar o conceito com suas próprias palavras.";

        var gapsText = gaps.Count > 0
            ? $"Lacunas a refinar: {string.Join("; ", gaps)}."
            : "Lacunas a refinar: explicação muito sólida; tente agora testar um caso-limite para consolidar ainda mais.";

        var feedbackSummary = $"{strengthsText} {gapsText}";

        var guidingQuestion = mastery.Value switch
        {
            "MASTERED" =>
                $"Excelente clareza sobre '{conceptTitle}'! Em qual situação limite ou exceção essa explicação deixaria de funcionar?",
            "DEVELOPING" when !hasExamplesOrAnalogies =>
                $"Você já domina parte de '{conceptTitle}'. Como explicaria esse conceito para um iniciante usando uma analogia do dia a dia?",
            "DEVELOPING" =>
                $"Bom avanço em '{conceptTitle}'! Qual é o passo intermediário mais crítico que conecta a causa ao resultado nesse conceito?",
            _ =>
                $"Vamos simplificar '{conceptTitle}': qual é o problema central que esse conceito resolve, em uma frase bem direta?"
        };

        return new FeynmanEvaluationResult(
            clarityScore,
            mastery.Value,
            feedbackSummary,
            guidingQuestion);
    }
}
