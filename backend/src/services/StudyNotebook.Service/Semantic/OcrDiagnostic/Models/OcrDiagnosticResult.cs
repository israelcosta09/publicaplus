namespace PublicaPlus.StudyNotebook.Service.Semantic.OcrDiagnostic.Models;

public sealed record OcrDiagnosticResult(
    string MasteryStatus,
    IReadOnlyList<string> Strengths,
    string ConceptualGap,
    string NextHint,
    string FormattedFeedback);
