namespace PublicaPlus.AiOrchestration.Service.Semantic.Orchestration.Models;

public sealed record OcrDiagnosticInferenceResponse(
    string ExtractedText,
    bool IsCorrect,
    string DiagnosticSummary,
    IReadOnlyList<string> DetectedErrors,
    string SuggestedNextStep,
    string Provider);
