namespace PublicaPlus.SharedKernel.Domain.Events;

public sealed record PlannedCourseRef(
    string CourseCode,
    string CourseName);

public sealed record DegreePlanImported(
    Guid StudentId,
    string CurrentQuarter,
    IReadOnlyList<PlannedCourseRef> PlannedCourses,
    string? AuthorizationHeader);
