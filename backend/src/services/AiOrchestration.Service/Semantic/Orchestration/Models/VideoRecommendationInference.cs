namespace PublicaPlus.AiOrchestration.Service.Semantic.Orchestration.Models;

public sealed record VideoRecommendationInferenceRequest(
    string CourseCode,
    string ConceptTitle,
    string? CourseName = null);

public sealed record VideoRecommendationInferenceResponse(
    string Title,
    string VideoUrl,
    int StartSeconds,
    string Provider);
