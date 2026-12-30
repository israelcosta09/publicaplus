using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using PublicaPlus.SharedKernel.Domain.Attributes;
using PublicaPlus.SharedKernel.Domain.Identity;

namespace PublicaPlus.ReviewReminders.Service.Domain.MindMap;

[AggregateRoot]
public sealed class MindMapNode
{
    public MindMapNodeId Id { get; set; }

    public StudentId StudentId { get; set; }

    [Required(ErrorMessage = "Course code is required.")]
    [StringLength(40, MinimumLength = 2, ErrorMessage = "Course code must be between 2 and 40 characters.")]
    public string CourseCode { get; set; } = string.Empty;

    [Required(ErrorMessage = "Concept title is required.")]
    [StringLength(200, MinimumLength = 2, ErrorMessage = "Concept title must be between 2 and 200 characters.")]
    public string ConceptTitle { get; set; } = string.Empty;

    public MindMapNodeId? ParentNodeId { get; set; }

    public MasteryStatus MasteryStatus { get; set; } = MasteryStatus.InProgress;

    [StringLength(2000, ErrorMessage = "Notes must be at most 2000 characters.")]
    public string Notes { get; set; } = string.Empty;

    public DateTimeOffset UpdatedAt { get; set; }

    private MindMapNode()
    {
    }

    [JsonConstructor]
    public MindMapNode(
        MindMapNodeId id,
        StudentId studentId,
        string courseCode,
        string conceptTitle,
        MindMapNodeId? parentNodeId,
        MasteryStatus masteryStatus,
        string? notes,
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

        Id = id;
        StudentId = studentId;
        CourseCode = courseCode.Trim().ToUpperInvariant();
        ConceptTitle = conceptTitle.Trim();
        ParentNodeId = parentNodeId is { Value: var parentGuid } && parentGuid == Guid.Empty
            ? null
            : parentNodeId;

        if (ParentNodeId.HasValue && id.Value != Guid.Empty && ParentNodeId.Value == id)
        {
            throw new ArgumentException("A mind map node cannot be its own parent.", nameof(parentNodeId));
        }

        MasteryStatus = string.IsNullOrWhiteSpace(masteryStatus.Code)
            ? MasteryStatus.InProgress
            : MasteryStatus.From(masteryStatus.Code);
        Notes = notes?.Trim() ?? string.Empty;
        UpdatedAt = updatedAt == default ? DateTimeOffset.UtcNow : updatedAt;
    }

    public void Launch()
    {
        if (Id.Value == Guid.Empty)
        {
            throw new ArgumentException("Mind map node identifier is required.", nameof(Id));
        }

        if (StudentId.Value == Guid.Empty)
        {
            throw new ArgumentException("Student identifier is required.", nameof(StudentId));
        }

        if (UpdatedAt == default)
        {
            UpdatedAt = DateTimeOffset.UtcNow;
        }
    }

    public void Update(
        string courseCode,
        string conceptTitle,
        MindMapNodeId? parentNodeId,
        MasteryStatus masteryStatus,
        string? notes)
    {
        if (string.IsNullOrWhiteSpace(courseCode))
        {
            throw new ArgumentException("Course code is required.", nameof(courseCode));
        }

        if (string.IsNullOrWhiteSpace(conceptTitle))
        {
            throw new ArgumentException("Concept title is required.", nameof(conceptTitle));
        }

        var normalizedParentNodeId = parentNodeId is { Value: var parentGuid } && parentGuid == Guid.Empty
            ? null
            : parentNodeId;

        if (normalizedParentNodeId.HasValue && normalizedParentNodeId.Value == Id)
        {
            throw new ArgumentException("A mind map node cannot be its own parent.", nameof(parentNodeId));
        }

        CourseCode = courseCode.Trim().ToUpperInvariant();
        ConceptTitle = conceptTitle.Trim();
        ParentNodeId = normalizedParentNodeId;
        MasteryStatus = MasteryStatus.From(masteryStatus.Code);
        Notes = notes?.Trim() ?? string.Empty;
        UpdatedAt = DateTimeOffset.UtcNow;
    }
}
