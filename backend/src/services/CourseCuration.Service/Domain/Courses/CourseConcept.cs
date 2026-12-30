using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using PublicaPlus.SharedKernel.Domain.Attributes;
using PublicaPlus.SharedKernel.Domain.Identity;

namespace PublicaPlus.CourseCuration.Service.Domain.Courses;

[Entity]
public sealed class CourseConcept
{
    public CourseConceptId Id { get; set; }

    public CuratedCourseId CuratedCourseId { get; set; }

    public StudentId StudentId { get; set; }

    [Required(ErrorMessage = "Concept title is required.")]
    [StringLength(200, MinimumLength = 2, ErrorMessage = "Concept title must be between 2 and 200 characters.")]
    public string Title { get; set; } = string.Empty;

    public int OrderIndex { get; set; }

    public bool Confirmed { get; set; }

    private CourseConcept()
    {
    }

    [JsonConstructor]
    public CourseConcept(
        CourseConceptId id,
        CuratedCourseId curatedCourseId,
        StudentId studentId,
        string title,
        int orderIndex,
        bool confirmed)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            throw new ArgumentException("Concept title is required.", nameof(title));
        }

        Id = id.Value == Guid.Empty ? CourseConceptId.New() : id;
        CuratedCourseId = curatedCourseId;
        StudentId = studentId;
        Title = title.Trim();
        OrderIndex = orderIndex < 0 ? 0 : orderIndex;
        Confirmed = confirmed;
    }

    public void AttachToCourse(CuratedCourseId curatedCourseId, StudentId studentId, int fallbackOrderIndex)
    {
        if (Id.Value == Guid.Empty)
        {
            Id = CourseConceptId.New();
        }

        CuratedCourseId = curatedCourseId;
        StudentId = studentId;
        if (OrderIndex < 0)
        {
            OrderIndex = fallbackOrderIndex;
        }
    }

    public void Update(string title, int orderIndex, bool confirmed)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            throw new ArgumentException("Concept title is required.", nameof(title));
        }

        Title = title.Trim();
        OrderIndex = orderIndex < 0 ? 0 : orderIndex;
        Confirmed = confirmed;
    }
}
