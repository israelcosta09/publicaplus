namespace PublicaPlus.AiOrchestration.Service.Semantic.Orchestration.Models;

public sealed record FeynmanInferenceRequest(
    string ConceptTitle,
    string StudentExplanation,
    string? ConceptDescription = null,
    string? ReferenceContext = null);
