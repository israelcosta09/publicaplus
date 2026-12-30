namespace PublicaPlus.SharedKernel.Domain.Events;

public sealed record PlannedCourseRef(
    string CourseCode,
    string CourseName);

public sealed record DegreePlanCreated(
    Guid DegreePlanId,
    Guid StudentId,
    string InterdisciplinaryDegree,
    string SpecificDegree,
    string CurrentQuarter,
    string OnboardingMode,
    DateTimeOffset OccurredAt,
    IReadOnlyList<PlannedCourseRef> PlannedCourses,
    string? AuthorizationHeader = null);
