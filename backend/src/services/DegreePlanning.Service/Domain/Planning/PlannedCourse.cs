using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using PublicaPlus.SharedKernel.Domain.Attributes;
using PublicaPlus.SharedKernel.Domain.Identity;

namespace PublicaPlus.DegreePlanning.Service.Domain.Planning;

[Entity]
public sealed class PlannedCourse
{
    public PlannedCourseId Id { get; set; }

    public DegreePlanId DegreePlanId { get; set; }

    public StudentId StudentId { get; set; }

    public CourseCode CourseCode { get; set; }

    [Required(ErrorMessage = "Course name is required.")]
    [StringLength(200, MinimumLength = 2, ErrorMessage = "Course name must be between 2 and 200 characters.")]
    public string CourseName { get; set; } = string.Empty;

    public AcademicQuarter Quarter { get; set; }

    public CourseStatus Status { get; set; } = CourseStatus.Planned;

    public CourseGrade? Grade { get; set; }

    public CreditsTpei Credits { get; set; }

    private PlannedCourse()
    {
    }

    [JsonConstructor]
    public PlannedCourse(
        PlannedCourseId id,
        DegreePlanId degreePlanId,
        StudentId studentId,
        CourseCode courseCode,
        string courseName,
        AcademicQuarter quarter,
        CourseStatus status,
        CourseGrade? grade,
        CreditsTpei credits)
    {
        if (string.IsNullOrWhiteSpace(courseName))
        {
            throw new ArgumentException("Course name is required.", nameof(courseName));
        }

        Id = id.Value == Guid.Empty ? PlannedCourseId.New() : id;
        DegreePlanId = degreePlanId;
        StudentId = studentId;
        CourseCode = CourseCode.From(courseCode.Value);
        CourseName = courseName.Trim();
        Quarter = AcademicQuarter.From(quarter.Value);
        Status = string.IsNullOrWhiteSpace(status.Value) ? CourseStatus.Planned : CourseStatus.From(status.Value);
        Grade = grade is { Value: { Length: > 0 } rawGrade } ? CourseGrade.From(rawGrade) : null;
        Credits = credits;
    }

    public void BindToPlan(DegreePlanId degreePlanId, StudentId studentId)
    {
        DegreePlanId = degreePlanId;
        StudentId = studentId;
        if (Id.Value == Guid.Empty)
        {
            Id = PlannedCourseId.New();
        }
    }

    public void UpdateStatus(CourseStatus status, CourseGrade? grade)
    {
        Status = CourseStatus.From(status.Value);
        Grade = grade is { Value: { Length: > 0 } rawGrade } ? CourseGrade.From(rawGrade) : null;
    }

    public void MoveToQuarter(AcademicQuarter targetQuarter)
    {
        Quarter = AcademicQuarter.From(targetQuarter.Value);
    }
}
