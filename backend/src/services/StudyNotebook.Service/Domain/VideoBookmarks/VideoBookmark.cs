using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using PublicaPlus.SharedKernel.Domain.Attributes;
using PublicaPlus.SharedKernel.Domain.Identity;
using PublicaPlus.StudyNotebook.Service.Domain.Notebook;

namespace PublicaPlus.StudyNotebook.Service.Domain.VideoBookmarks;

[AggregateRoot]
public sealed class VideoBookmark
{
    public VideoBookmarkId Id { get; set; }

    public StudentId StudentId { get; set; }

    public NotebookPageId? NotebookPageId { get; set; }

    [Required(ErrorMessage = "Course code is required.")]
    [StringLength(40, MinimumLength = 2, ErrorMessage = "Course code must be between 2 and 40 characters.")]
    public string CourseCode { get; set; } = string.Empty;

    [Required(ErrorMessage = "Video URL is required.")]
    [StringLength(500, MinimumLength = 5, ErrorMessage = "Video URL must be between 5 and 500 characters.")]
    public string VideoUrl { get; set; } = string.Empty;

    [Required(ErrorMessage = "Bookmark title is required.")]
    [StringLength(200, MinimumLength = 2, ErrorMessage = "Bookmark title must be between 2 and 200 characters.")]
    public string Title { get; set; } = string.Empty;

    public int TimestampSeconds { get; set; }

    [StringLength(1000, ErrorMessage = "Concept note must be at most 1000 characters.")]
    public string ConceptNote { get; set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }

    private VideoBookmark()
    {
    }

    [JsonConstructor]
    public VideoBookmark(
        VideoBookmarkId id,
        StudentId studentId,
        NotebookPageId? notebookPageId,
        string courseCode,
        string videoUrl,
        string title,
        int timestampSeconds,
        string? conceptNote,
        DateTimeOffset createdAt,
        DateTimeOffset updatedAt)
    {
        if (string.IsNullOrWhiteSpace(courseCode))
        {
            throw new ArgumentException("Course code is required.", nameof(courseCode));
        }

        if (string.IsNullOrWhiteSpace(videoUrl))
        {
            throw new ArgumentException("Video URL is required.", nameof(videoUrl));
        }

        if (string.IsNullOrWhiteSpace(title))
        {
            throw new ArgumentException("Bookmark title is required.", nameof(title));
        }

        if (timestampSeconds < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(timestampSeconds), "Timestamp cannot be negative.");
        }

        var now = DateTimeOffset.UtcNow;

        Id = id;
        StudentId = studentId;
        NotebookPageId = notebookPageId;
        CourseCode = courseCode.Trim().ToUpperInvariant();
        VideoUrl = videoUrl.Trim();
        Title = title.Trim();
        TimestampSeconds = timestampSeconds;
        ConceptNote = string.IsNullOrWhiteSpace(conceptNote) ? string.Empty : conceptNote.Trim();
        CreatedAt = createdAt == default ? now : createdAt;
        UpdatedAt = updatedAt == default ? now : updatedAt;
    }

    public void UpdateDetails(
        NotebookPageId? notebookPageId,
        string courseCode,
        string videoUrl,
        string title,
        int timestampSeconds,
        string? conceptNote)
    {
        if (string.IsNullOrWhiteSpace(courseCode))
        {
            throw new ArgumentException("Course code is required.", nameof(courseCode));
        }

        if (string.IsNullOrWhiteSpace(videoUrl))
        {
            throw new ArgumentException("Video URL is required.", nameof(videoUrl));
        }

        if (string.IsNullOrWhiteSpace(title))
        {
            throw new ArgumentException("Bookmark title is required.", nameof(title));
        }

        if (timestampSeconds < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(timestampSeconds), "Timestamp cannot be negative.");
        }

        NotebookPageId = notebookPageId;
        CourseCode = courseCode.Trim().ToUpperInvariant();
        VideoUrl = videoUrl.Trim();
        Title = title.Trim();
        TimestampSeconds = timestampSeconds;
        ConceptNote = string.IsNullOrWhiteSpace(conceptNote) ? string.Empty : conceptNote.Trim();
        UpdatedAt = DateTimeOffset.UtcNow;
    }
}
