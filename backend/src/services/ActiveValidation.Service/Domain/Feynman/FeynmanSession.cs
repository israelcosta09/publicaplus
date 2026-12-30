using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using PublicaPlus.SharedKernel.Domain.Attributes;
using PublicaPlus.SharedKernel.Domain.Identity;

namespace PublicaPlus.ActiveValidation.Service.Domain.Feynman;

[AggregateRoot]
public sealed class FeynmanSession
{
    public FeynmanSessionId Id { get; set; }

    public StudentId StudentId { get; set; }

    [Required(ErrorMessage = "Course code is required.")]
    [StringLength(40, MinimumLength = 2, ErrorMessage = "Course code must be between 2 and 40 characters.")]
    public string CourseCode { get; set; } = string.Empty;

    [Required(ErrorMessage = "Concept title is required.")]
    [StringLength(200, MinimumLength = 2, ErrorMessage = "Concept title must be between 2 and 200 characters.")]
    public string ConceptTitle { get; set; } = string.Empty;

    [StringLength(8000, ErrorMessage = "Student explanation must be at most 8000 characters.")]
    public string StudentExplanation { get; set; } = string.Empty;

    [Range(0, 100, ErrorMessage = "Clarity score must be between 0 and 100.")]
    public int ClarityScore { get; set; }

    public MasteryLevel MasteryLevel { get; set; } = MasteryLevel.NeedsReview;

    [StringLength(2000, ErrorMessage = "Feedback summary must be at most 2000 characters.")]
    public string FeedbackSummary { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "Guiding question must be at most 500 characters.")]
    public string GuidingQuestion { get; set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }

    private FeynmanSession()
    {
    }

    [JsonConstructor]
    public FeynmanSession(
        FeynmanSessionId id,
        StudentId studentId,
        string courseCode,
        string conceptTitle,
        string? studentExplanation,
        int clarityScore,
        MasteryLevel masteryLevel,
        string? feedbackSummary,
        string? guidingQuestion,
        DateTimeOffset createdAt,
        DateTimeOffset updatedAt)
    {
        if (string.IsNullOrWhiteSpace(courseCode))
        {
            throw new ArgumentException("Course code is required.", nameof(courseCode));
        }

        if (string.IsNullOrWhiteSpace(conceptTitle))
        {
            throw new ArgumentException("Concept title is required.", nameof(conceptTitle));
        }

        if (clarityScore is < 0 or > 100)
        {
            throw new ArgumentOutOfRangeException(nameof(clarityScore), "Clarity score must be between 0 and 100.");
        }

        var now = DateTimeOffset.UtcNow;

        Id = id;
        StudentId = studentId;
        CourseCode = courseCode.Trim().ToUpperInvariant();
        ConceptTitle = conceptTitle.Trim();
        StudentExplanation = string.IsNullOrWhiteSpace(studentExplanation) ? string.Empty : studentExplanation.Trim();
        ClarityScore = clarityScore;
        MasteryLevel = string.IsNullOrWhiteSpace(masteryLevel.Value)
            ? MasteryLevel.FromClarityScore(clarityScore)
            : MasteryLevel.From(masteryLevel.Value);
        FeedbackSummary = string.IsNullOrWhiteSpace(feedbackSummary) ? string.Empty : feedbackSummary.Trim();
        GuidingQuestion = string.IsNullOrWhiteSpace(guidingQuestion) ? string.Empty : guidingQuestion.Trim();
        CreatedAt = createdAt == default ? now : createdAt;
        UpdatedAt = updatedAt == default ? now : updatedAt;
    }

    public void ApplyEvaluation(
        string studentExplanation,
        int clarityScore,
        MasteryLevel masteryLevel,
        string feedbackSummary,
        string guidingQuestion)
    {
        if (string.IsNullOrWhiteSpace(studentExplanation))
        {
            throw new ArgumentException("Student explanation is required.", nameof(studentExplanation));
        }

        if (clarityScore is < 0 or > 100)
        {
            throw new ArgumentOutOfRangeException(nameof(clarityScore), "Clarity score must be between 0 and 100.");
        }

        StudentExplanation = studentExplanation.Trim();
        ClarityScore = clarityScore;
        MasteryLevel = MasteryLevel.From(masteryLevel.Value);
        FeedbackSummary = feedbackSummary.Trim();
        GuidingQuestion = guidingQuestion.Trim();
        UpdatedAt = DateTimeOffset.UtcNow;
    }
}
