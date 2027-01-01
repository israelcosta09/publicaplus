namespace PublicaPlus.StudyNotebook.Service.Semantic.Preparation;

public sealed record CoursePreparationRequested(
    Guid StudentId,
    string CourseCode,
    IReadOnlyList<string> Concepts,
    string? AuthorizationHeader,
    string? SourceText = null);

public sealed record CoursePreparationRequest(
    string CourseCode,
    IReadOnlyList<string> Concepts,
    bool ReplaceExisting = false,
    string? SourceText = null);

public sealed record DegreePlanPreparationRequest(
    IReadOnlyList<CoursePreparationRequest> Courses);

public sealed record CoursePreparationStep(
    string Label,
    string Status);

public sealed record CoursePreparationStatus(
    string CourseCode,
    string Status,
    int CompletedTasks,
    int TotalTasks,
    int Percentage,
    string CurrentStep,
    IReadOnlyList<CoursePreparationStep> Steps);
