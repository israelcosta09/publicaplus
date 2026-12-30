using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using PublicaPlus.SharedKernel.Domain.Attributes;
using PublicaPlus.SharedKernel.Domain.Identity;

namespace PublicaPlus.VideoIndexing.Service.Domain.Videos;

[AggregateRoot]
public sealed class IndexedVideo
{
    public VideoIndexId Id { get; set; }

    public StudentId StudentId { get; set; }

    [Required(ErrorMessage = "Course code is required.")]
    [StringLength(40, MinimumLength = 2, ErrorMessage = "Course code must be between 2 and 40 characters.")]
    public string CourseCode { get; set; } = string.Empty;

    [Required(ErrorMessage = "Concept title is required.")]
    [StringLength(200, MinimumLength = 2, ErrorMessage = "Concept title must be between 2 and 200 characters.")]
    public string ConceptTitle { get; set; } = string.Empty;

    [Required(ErrorMessage = "Video URL is required.")]
    [StringLength(1000, MinimumLength = 5, ErrorMessage = "Video URL must be between 5 and 1000 characters.")]
    public string VideoUrl { get; set; } = string.Empty;

    [Required(ErrorMessage = "Video title is required.")]
    [StringLength(200, MinimumLength = 2, ErrorMessage = "Video title must be between 2 and 200 characters.")]
    public string VideoTitle { get; set; } = string.Empty;

    [Range(0, int.MaxValue, ErrorMessage = "Timestamp seconds must be non-negative.")]
    public int TimestampSeconds { get; set; }

    [StringLength(2000, ErrorMessage = "Note must be at most 2000 characters.")]
    public string Note { get; set; } = string.Empty;

    public DateTimeOffset UpdatedAt { get; set; }

    private IndexedVideo()
    {
    }

    [JsonConstructor]
    public IndexedVideo(
        VideoIndexId id,
        StudentId studentId,
        string courseCode,
        string conceptTitle,
        string videoUrl,
        string videoTitle,
        int timestampSeconds,
        string? note,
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

        if (string.IsNullOrWhiteSpace(videoUrl))
        {
            throw new ArgumentException("Video URL is required.", nameof(videoUrl));
        }

        if (string.IsNullOrWhiteSpace(videoTitle))
        {
            throw new ArgumentException("Video title is required.", nameof(videoTitle));
        }

        if (timestampSeconds < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(timestampSeconds), "Timestamp seconds cannot be negative.");
        }

        Id = id;
        StudentId = studentId;
        CourseCode = courseCode.Trim().ToUpperInvariant();
        ConceptTitle = conceptTitle.Trim();
        VideoUrl = videoUrl.Trim();
        VideoTitle = videoTitle.Trim();
        TimestampSeconds = timestampSeconds;
        Note = string.IsNullOrWhiteSpace(note) ? string.Empty : note.Trim();
        UpdatedAt = updatedAt == default ? DateTimeOffset.UtcNow : updatedAt;
    }

    public void UpdateDetails(
        string courseCode,
        string conceptTitle,
        string videoUrl,
        string videoTitle,
        int timestampSeconds,
        string? note)
    {
        if (string.IsNullOrWhiteSpace(courseCode))
        {
            throw new ArgumentException("Course code is required.", nameof(courseCode));
        }

        if (string.IsNullOrWhiteSpace(conceptTitle))
        {
            throw new ArgumentException("Concept title is required.", nameof(conceptTitle));
        }

        if (string.IsNullOrWhiteSpace(videoUrl))
        {
            throw new ArgumentException("Video URL is required.", nameof(videoUrl));
        }

        if (string.IsNullOrWhiteSpace(videoTitle))
        {
            throw new ArgumentException("Video title is required.", nameof(videoTitle));
        }

        if (timestampSeconds < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(timestampSeconds), "Timestamp seconds cannot be negative.");
        }

        CourseCode = courseCode.Trim().ToUpperInvariant();
        ConceptTitle = conceptTitle.Trim();
        VideoUrl = videoUrl.Trim();
        VideoTitle = videoTitle.Trim();
        TimestampSeconds = timestampSeconds;
        Note = string.IsNullOrWhiteSpace(note) ? string.Empty : note.Trim();
        UpdatedAt = DateTimeOffset.UtcNow;
    }
}
