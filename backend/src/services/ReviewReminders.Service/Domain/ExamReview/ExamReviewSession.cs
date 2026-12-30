using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using PublicaPlus.SharedKernel.Domain.Attributes;
using PublicaPlus.SharedKernel.Domain.Identity;

namespace PublicaPlus.ReviewReminders.Service.Domain.ExamReview;

[AggregateRoot]
public sealed class ExamReviewSession
{
    public ExamReviewSessionId Id { get; set; }

    public StudentId StudentId { get; set; }

    [Required(ErrorMessage = "Course code is required.")]
    [StringLength(40, MinimumLength = 2, ErrorMessage = "Course code must be between 2 and 40 characters.")]
    public string CourseCode { get; set; } = string.Empty;

    [Required(ErrorMessage = "Session title is required.")]
    [StringLength(200, MinimumLength = 2, ErrorMessage = "Session title must be between 2 and 200 characters.")]
    public string Title { get; set; } = string.Empty;

    public DateTimeOffset TargetExamDate { get; set; }

    public string FocusConceptsJson { get; set; } = "[]";

    public bool Completed { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset? CompletedAt { get; set; }

    private ExamReviewSession()
    {
    }

    [JsonConstructor]
    public ExamReviewSession(
        ExamReviewSessionId id,
        StudentId studentId,
        string courseCode,
        string title,
        DateTimeOffset targetExamDate,
        string? focusConceptsJson,
        bool completed,
        DateTimeOffset createdAt,
        DateTimeOffset? completedAt)
    {
        if (string.IsNullOrWhiteSpace(courseCode))
        {
            throw new ArgumentException("Course code is required.", nameof(courseCode));
        }

        if (string.IsNullOrWhiteSpace(title))
        {
            throw new ArgumentException("Session title is required.", nameof(title));
        }

        Id = id;
        StudentId = studentId;
        CourseCode = courseCode.Trim().ToUpperInvariant();
        Title = title.Trim();
        TargetExamDate = targetExamDate;
        FocusConceptsJson = string.IsNullOrWhiteSpace(focusConceptsJson)
            ? "[]"
            : focusConceptsJson.Trim();
        Completed = completed;
        CreatedAt = createdAt == default ? DateTimeOffset.UtcNow : createdAt;
        CompletedAt = completedAt;
    }

    public void Launch()
    {
        if (Id.Value == Guid.Empty)
        {
            throw new ArgumentException("Exam review session identifier is required.", nameof(Id));
        }

        if (StudentId.Value == Guid.Empty)
        {
            throw new ArgumentException("Student identifier is required.", nameof(StudentId));
        }

        if (CreatedAt == default)
        {
            CreatedAt = DateTimeOffset.UtcNow;
        }
    }

    public void MarkCompleted()
    {
        Completed = true;
        CompletedAt ??= DateTimeOffset.UtcNow;
    }
}
