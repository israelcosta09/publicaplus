using System.Text.RegularExpressions;
using PublicaPlus.CourseCuration.Service.Semantic.ConceptExtraction.Models;

namespace PublicaPlus.CourseCuration.Service.Semantic.ConceptExtraction;

public sealed partial class DeterministicConceptExtractor
{
    public const int MaxConcepts = 20;

    [GeneratedRegex(@"^\s*(?:[-*•–—]+|\d+(?:\.\d+)*[\)\.\-:]?|(?:unidade|unit|m[oó]dulo|module|tema|topic|aula|semana|week)\s*\d*\s*[:\-–]?)\s*", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
    internal static partial Regex LeadingMarkerRegex();

    [GeneratedRegex(@"\s+", RegexOptions.Compiled)]
    internal static partial Regex MultiWhitespaceRegex();

    public IReadOnlyList<ExtractedConcept> Extract(string? syllabusText, string? courseName = null)
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var concepts = new List<ExtractedConcept>();

        if (!string.IsNullOrWhiteSpace(syllabusText))
        {
            var rawSegments = syllabusText.Split(
                ['\r', '\n', ';'],
                StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

            foreach (var segment in rawSegments)
            {
                if (concepts.Count >= MaxConcepts)
                {
                    break;
                }

                var cleaned = CleanSegment(segment);
                if (cleaned.Length < 3 || cleaned.Length > 200)
                {
                    continue;
                }

                if (seen.Add(cleaned))
                {
                    concepts.Add(new ExtractedConcept(cleaned, concepts.Count));
                }
            }
        }

        if (concepts.Count > 0)
        {
            return concepts;
        }

        var label = string.IsNullOrWhiteSpace(courseName) ? "Disciplina" : courseName.Trim();
        return
        [
            new ExtractedConcept($"Fundamentos de {label}", 0),
            new ExtractedConcept($"Métodos Centrais de {label}", 1),
            new ExtractedConcept($"Problemas Aplicados de {label}", 2)
        ];
    }

    public string CleanSegment(string raw)
    {
        var stripped = LeadingMarkerRegex().Replace(raw, string.Empty);
        var normalized = MultiWhitespaceRegex().Replace(stripped, " ").Trim().TrimEnd('.', ',');
        return normalized.Length > 200 ? normalized[..200].Trim() : normalized;
    }
}
