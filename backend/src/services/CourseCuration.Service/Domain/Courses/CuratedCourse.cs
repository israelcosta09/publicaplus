using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using PublicaPlus.CourseCuration.Service.Domain.Events;
using PublicaPlus.SharedKernel.Domain.Attributes;
using PublicaPlus.SharedKernel.Domain.Identity;

namespace PublicaPlus.CourseCuration.Service.Domain.Courses;

[AggregateRoot]
public sealed class CuratedCourse
{
    public CuratedCourseId Id { get; set; }

    public StudentId StudentId { get; set; }

    [Required(ErrorMessage = "Course code is required.")]
    [StringLength(40, MinimumLength = 1, ErrorMessage = "Course code must be between 1 and 40 characters.")]
    public string CourseCode { get; set; } = string.Empty;

    [Required(ErrorMessage = "Course name is required.")]
    [StringLength(200, MinimumLength = 2, ErrorMessage = "Course name must be between 2 and 200 characters.")]
    public string CourseName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Quarter is required.")]
    [StringLength(40, MinimumLength = 1, ErrorMessage = "Quarter must be between 1 and 40 characters.")]
    public string Quarter { get; set; } = string.Empty;

    public SyllabusSource SyllabusSource { get; set; } = SyllabusSource.Manual;

    public DateTimeOffset CreatedAt { get; set; }

    public List<CourseConcept> Concepts { get; set; } = [];

    public List<CourseCurated> EmittedEvents { get; } = [];

    private CuratedCourse()
    {
    }

    [JsonConstructor]
    public CuratedCourse(
        CuratedCourseId id,
        StudentId studentId,
        string courseCode,
        string courseName,
        string quarter,
        SyllabusSource syllabusSource,
        DateTimeOffset createdAt,
        List<CourseConcept>? concepts = null)
    {
        if (string.IsNullOrWhiteSpace(courseCode))
        {
            throw new ArgumentException("Course code is required.", nameof(courseCode));
        }

        if (string.IsNullOrWhiteSpace(courseName))
        {
            throw new ArgumentException("Course name is required.", nameof(courseName));
        }

        if (string.IsNullOrWhiteSpace(quarter))
        {
            throw new ArgumentException("Quarter is required.", nameof(quarter));
        }

        Id = id;
        StudentId = studentId;
        CourseCode = courseCode.Trim();
        CourseName = courseName.Trim();
        Quarter = quarter.Trim();
        SyllabusSource = string.IsNullOrWhiteSpace(syllabusSource.Code)
            ? SyllabusSource.Manual
            : SyllabusSource.From(syllabusSource.Code);
        CreatedAt = createdAt == default ? DateTimeOffset.UtcNow : createdAt;
        Concepts = concepts ?? [];
    }

    public void Launch()
    {
        if (Id.Value == Guid.Empty)
        {
            throw new ArgumentException("Curated course identifier is required.", nameof(Id));
        }

        if (StudentId.Value == Guid.Empty)
        {
            throw new ArgumentException("Student identifier is required.", nameof(StudentId));
        }

        if (CreatedAt == default)
        {
            CreatedAt = DateTimeOffset.UtcNow;
        }

        for (var i = 0; i < Concepts.Count; i++)
        {
            Concepts[i].AttachToCourse(Id, StudentId, i);
        }

        EmittedEvents.Add(new CourseCurated(
            Id,
            StudentId,
            CourseCode,
            CourseName,
            Quarter,
            SyllabusSource,
            CreatedAt));
    }

    public void Update(
        string courseCode,
        string courseName,
        string quarter,
        SyllabusSource syllabusSource)
    {
        if (string.IsNullOrWhiteSpace(courseCode))
        {
            throw new ArgumentException("Course code is required.", nameof(courseCode));
        }

        if (string.IsNullOrWhiteSpace(courseName))
        {
            throw new ArgumentException("Course name is required.", nameof(courseName));
        }

        if (string.IsNullOrWhiteSpace(quarter))
        {
            throw new ArgumentException("Quarter is required.", nameof(quarter));
        }

        CourseCode = courseCode.Trim();
        CourseName = courseName.Trim();
        Quarter = quarter.Trim();
        SyllabusSource = SyllabusSource.From(syllabusSource.Code);
    }
}
