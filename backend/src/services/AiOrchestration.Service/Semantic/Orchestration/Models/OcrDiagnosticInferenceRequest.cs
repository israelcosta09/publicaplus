namespace PublicaPlus.AiOrchestration.Service.Semantic.Orchestration.Models;

public sealed record OcrDiagnosticInferenceRequest(
    string ImageBase64,
    string MimeType = "image/png",
    string? ExerciseContext = null,
    string? ExpectedAnswer = null);
