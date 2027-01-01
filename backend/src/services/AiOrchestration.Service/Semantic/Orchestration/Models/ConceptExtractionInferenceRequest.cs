namespace PublicaPlus.AiOrchestration.Service.Semantic.Orchestration.Models;

public sealed record ConceptExtractionInferenceRequest(
    string? SourceText = null,
    string? SubjectHint = null,
    int MaxConcepts = 8,
    string? ImageBase64 = null,
    string? ImageMimeType = null);
