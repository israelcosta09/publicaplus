using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using PublicaPlus.SharedKernel.Domain.Attributes;
using PublicaPlus.SharedKernel.Domain.Identity;

namespace PublicaPlus.StudyNotebook.Service.Domain.GuidedExercises;

[AggregateRoot]
public sealed class GuidedExercise
{
    public static readonly string[] AllowedMasteryStatuses = ["PENDING", "PARTIAL", "MASTERED"];

    public GuidedExerciseId Id { get; set; }

    public StudentId StudentId { get; set; }

    [Required(ErrorMessage = "Course code is required.")]
    [StringLength(40, MinimumLength = 2, ErrorMessage = "Course code must be between 2 and 40 characters.")]
    public string CourseCode { get; set; } = string.Empty;

    [Required(ErrorMessage = "Concept title is required.")]
    [StringLength(200, MinimumLength = 2, ErrorMessage = "Concept title must be between 2 and 200 characters.")]
    public string ConceptTitle { get; set; } = string.Empty;

    [Required(ErrorMessage = "Prompt is required.")]
    [StringLength(4000, MinimumLength = 2, ErrorMessage = "Prompt must be between 2 and 4000 characters.")]
    public string Prompt { get; set; } = string.Empty;

    [StringLength(4000, ErrorMessage = "Expected key steps must be at most 4000 characters.")]
    public string ExpectedKeySteps { get; set; } = string.Empty;

    [StringLength(8000, ErrorMessage = "Student answer text must be at most 8000 characters.")]
    public string? StudentAnswerText { get; set; }

    public string? OcrImageBase64 { get; set; }

    public string? DiagnosticFeedback { get; set; }

    [StringLength(20, ErrorMessage = "Mastery status must be at most 20 characters.")]
    public string MasteryStatus { get; set; } = "PENDING";

    public DateTimeOffset UpdatedAt { get; set; }

    private GuidedExercise()
    {
    }

    [JsonConstructor]
    public GuidedExercise(
        GuidedExerciseId id,
        StudentId studentId,
        string courseCode,
        string conceptTitle,
        string prompt,
        string? expectedKeySteps,
        string? studentAnswerText,
        string? ocrImageBase64,
        string? diagnosticFeedback,
        string? masteryStatus,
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

        if (string.IsNullOrWhiteSpace(prompt))
        {
            throw new ArgumentException("Prompt is required.", nameof(prompt));
        }

        var normalizedStatus = string.IsNullOrWhiteSpace(masteryStatus)
            ? "PENDING"
            : masteryStatus.Trim().ToUpperInvariant();

        if (!AllowedMasteryStatuses.Contains(normalizedStatus))
        {
            throw new ArgumentException(
                "Mastery status must be one of: PENDING, PARTIAL, MASTERED.",
                nameof(masteryStatus));
        }

        Id = id;
        StudentId = studentId;
        CourseCode = courseCode.Trim().ToUpperInvariant();
        ConceptTitle = conceptTitle.Trim();
        Prompt = prompt.Trim();
        ExpectedKeySteps = string.IsNullOrWhiteSpace(expectedKeySteps) ? string.Empty : expectedKeySteps.Trim();
        StudentAnswerText = string.IsNullOrWhiteSpace(studentAnswerText) ? null : studentAnswerText.Trim();
        OcrImageBase64 = string.IsNullOrWhiteSpace(ocrImageBase64) ? null : ocrImageBase64.Trim();
        DiagnosticFeedback = string.IsNullOrWhiteSpace(diagnosticFeedback) ? null : diagnosticFeedback.Trim();
        MasteryStatus = normalizedStatus;
        UpdatedAt = updatedAt == default ? DateTimeOffset.UtcNow : updatedAt;
    }

    public void ApplyDiagnostic(
        string? studentAnswerText,
        string? ocrImageBase64,
        string diagnosticFeedback,
        string masteryStatus)
    {
        if (string.IsNullOrWhiteSpace(diagnosticFeedback))
        {
            throw new ArgumentException("Diagnostic feedback is required.", nameof(diagnosticFeedback));
        }

        var normalizedStatus = masteryStatus.Trim().ToUpperInvariant();
        if (!AllowedMasteryStatuses.Contains(normalizedStatus))
        {
            throw new ArgumentException(
                "Mastery status must be one of: PENDING, PARTIAL, MASTERED.",
                nameof(masteryStatus));
        }

        StudentAnswerText = string.IsNullOrWhiteSpace(studentAnswerText) ? null : studentAnswerText.Trim();
        OcrImageBase64 = string.IsNullOrWhiteSpace(ocrImageBase64) ? null : ocrImageBase64.Trim();
        DiagnosticFeedback = diagnosticFeedback.Trim();
        MasteryStatus = normalizedStatus;
        UpdatedAt = DateTimeOffset.UtcNow;
    }
}
