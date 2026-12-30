namespace PublicaPlus.StudyNotebook.Service.Semantic.Preparation;

public sealed record PrepareCourseContentCommand(
    Guid StudentId,
    string CourseCode,
    IReadOnlyList<string> Concepts,
    string? AuthorizationHeader);

public sealed record StartCoursePreparationRequest(
    string CourseCode,
    IReadOnlyList<string> Concepts);

public sealed record CoursePreparationStatusDto(
    string CourseCode,
    string Status,
    int CompletedTasks,
    int TotalTasks,
    int Percentage,
    string CurrentStep);
