using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using PublicaPlus.SharedKernel.Domain.Attributes;
using PublicaPlus.SharedKernel.Domain.Identity;

namespace PublicaPlus.StudyNotebook.Service.Domain.Notebook;

[AggregateRoot]
public sealed class NotebookPage
{
    public NotebookPageId Id { get; set; }

    public StudentId StudentId { get; set; }

    [Required(ErrorMessage = "Course code is required.")]
    [StringLength(40, MinimumLength = 2, ErrorMessage = "Course code must be between 2 and 40 characters.")]
    public string CourseCode { get; set; } = string.Empty;

    [Required(ErrorMessage = "Concept title is required.")]
    [StringLength(200, MinimumLength = 2, ErrorMessage = "Concept title must be between 2 and 200 characters.")]
    public string ConceptTitle { get; set; } = string.Empty;

    public string SceneJson { get; set; } = "{}";

    public string LatexBlocksJson { get; set; } = "[]";

    [StringLength(500, ErrorMessage = "Video URL must be at most 500 characters.")]
    public string? VideoUrl { get; set; }

    public int VideoTimestampSeconds { get; set; }

    public int OrderIndex { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }

    private NotebookPage()
    {
    }

    [JsonConstructor]
    public NotebookPage(
        NotebookPageId id,
        StudentId studentId,
        string courseCode,
        string conceptTitle,
        string? sceneJson,
        string? latexBlocksJson,
        string? videoUrl,
        int videoTimestampSeconds,
        DateTimeOffset updatedAt,
        int orderIndex = 0)
    {
        if (string.IsNullOrWhiteSpace(courseCode))
        {
            throw new ArgumentException("Course code is required.", nameof(courseCode));
        }

        if (string.IsNullOrWhiteSpace(conceptTitle))
        {
            throw new ArgumentException("Concept title is required.", nameof(conceptTitle));
        }

        if (videoTimestampSeconds < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(videoTimestampSeconds), "Video timestamp cannot be negative.");
        }

        Id = id;
        StudentId = studentId;
        CourseCode = courseCode.Trim().ToUpperInvariant();
        ConceptTitle = conceptTitle.Trim();
        SceneJson = string.IsNullOrWhiteSpace(sceneJson) ? "{}" : sceneJson.Trim();
        LatexBlocksJson = string.IsNullOrWhiteSpace(latexBlocksJson) ? "[]" : latexBlocksJson.Trim();
        VideoUrl = string.IsNullOrWhiteSpace(videoUrl) ? null : videoUrl.Trim();
        VideoTimestampSeconds = videoTimestampSeconds;
        OrderIndex = Math.Max(0, orderIndex);
        UpdatedAt = updatedAt == default ? DateTimeOffset.UtcNow : updatedAt;
    }

    public void UpdateContent(
        string courseCode,
        string conceptTitle,
        string? sceneJson,
        string? latexBlocksJson,
        string? videoUrl,
        int videoTimestampSeconds)
    {
        if (string.IsNullOrWhiteSpace(courseCode))
        {
            throw new ArgumentException("Course code is required.", nameof(courseCode));
        }

        if (string.IsNullOrWhiteSpace(conceptTitle))
        {
            throw new ArgumentException("Concept title is required.", nameof(conceptTitle));
        }

        if (videoTimestampSeconds < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(videoTimestampSeconds), "Video timestamp cannot be negative.");
        }

        CourseCode = courseCode.Trim().ToUpperInvariant();
        ConceptTitle = conceptTitle.Trim();
        SceneJson = string.IsNullOrWhiteSpace(sceneJson) ? "{}" : sceneJson.Trim();
        LatexBlocksJson = string.IsNullOrWhiteSpace(latexBlocksJson) ? "[]" : latexBlocksJson.Trim();
        VideoUrl = string.IsNullOrWhiteSpace(videoUrl) ? null : videoUrl.Trim();
        VideoTimestampSeconds = videoTimestampSeconds;
        UpdatedAt = DateTimeOffset.UtcNow;
    }
}
