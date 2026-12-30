namespace PublicaPlus.AiOrchestration.Service.Semantic.Orchestration.Models;

public sealed record ConceptExtractionInferenceRequest(
    string SourceText,
    string? SubjectHint = null,
    int MaxConcepts = 8);
