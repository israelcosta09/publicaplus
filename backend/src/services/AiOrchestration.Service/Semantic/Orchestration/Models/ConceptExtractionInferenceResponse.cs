namespace PublicaPlus.AiOrchestration.Service.Semantic.Orchestration.Models;

public sealed record ExtractedConceptItem(
    string Title,
    string Summary,
    string Difficulty,
    IReadOnlyList<string> Prerequisites);

public sealed record ConceptExtractionInferenceResponse(
    IReadOnlyList<ExtractedConceptItem> Concepts,
    string Provider);
