namespace PublicaPlus.AiOrchestration.Service.Semantic.Orchestration.Models;

public sealed record ExerciseGenerationInferenceRequest(
    string CourseCode,
    string ConceptTitle,
    int MaxExercises = 6,
    string? SourceText = null);

public sealed record GeneratedExerciseItem(
    string Prompt,
    string ExpectedKeySteps);

public sealed record ExerciseGenerationInferenceResponse(
    IReadOnlyList<GeneratedExerciseItem> Exercises,
    string Provider);
