namespace PublicaPlus.AiOrchestration.Service.Semantic.Orchestration.Models;

public sealed record SocraticTutorMessage(
    string Role,
    string Text);

public sealed record SocraticTutorTurnRequest(
    string CourseCode,
    string ConceptTitle,
    string Stage,
    IReadOnlyList<SocraticTutorMessage>? History,
    string? StudentMessage,
    string? CanvasImageBase64 = null,
    IReadOnlyList<string>? ExercisePrompts = null);

public sealed record SocraticTutorTurnResponse(
    string TutorReply,
    string NextStage,
    IReadOnlyList<string> DetectedGaps,
    string? SuggestedLatexFormula,
    string? SuggestedExercisePrompt,
    string MasterySignal);
