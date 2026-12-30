namespace PublicaPlus.AiOrchestration.Service.Semantic.Orchestration.Models;

public sealed record FeynmanInferenceResponse(
    int Score,
    string Summary,
    IReadOnlyList<string> Strengths,
    IReadOnlyList<string> Gaps,
    string NextPrompt,
    string Provider);
