using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using PublicaPlus.SharedKernel.Domain.Attributes;
using PublicaPlus.SharedKernel.Domain.Events;
using PublicaPlus.SharedKernel.Domain.Identity;

namespace PublicaPlus.DegreePlanning.Service.Domain.Planning;

[AggregateRoot]
public sealed class DegreePlan
{
    public DegreePlanId Id { get; set; }

    public StudentId StudentId { get; set; }

    public InterdisciplinaryDegree InterdisciplinaryDegree { get; set; } = InterdisciplinaryDegree.Bct;

    [Required(ErrorMessage = "Specific degree is required.")]
    [StringLength(150, MinimumLength = 2, ErrorMessage = "Specific degree must be between 2 and 150 characters.")]
    public string SpecificDegree { get; set; } = string.Empty;

    public AcademicQuarter CurrentQuarter { get; set; }

    public OnboardingMode OnboardingMode { get; set; } = OnboardingMode.Manual;

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset? UpdatedAt { get; set; }

    public List<PlannedCourse> Courses { get; set; } = [];

    public List<DegreePlanCreated> EmittedEvents { get; } = [];

    private DegreePlan()
    {
    }

    [JsonConstructor]
    public DegreePlan(
        DegreePlanId id,
        StudentId studentId,
        InterdisciplinaryDegree interdisciplinaryDegree,
        string specificDegree,
        AcademicQuarter currentQuarter,
        OnboardingMode onboardingMode,
        DateTimeOffset createdAt,
        DateTimeOffset? updatedAt,
        List<PlannedCourse>? courses)
    {
        if (string.IsNullOrWhiteSpace(specificDegree))
        {
            throw new ArgumentException("Specific degree is required.", nameof(specificDegree));
        }

        Id = id;
        StudentId = studentId;
        InterdisciplinaryDegree = string.IsNullOrWhiteSpace(interdisciplinaryDegree.Value)
            ? InterdisciplinaryDegree.Bct
            : InterdisciplinaryDegree.From(interdisciplinaryDegree.Value);
        SpecificDegree = specificDegree.Trim();
        CurrentQuarter = AcademicQuarter.From(currentQuarter.Value);
        OnboardingMode = string.IsNullOrWhiteSpace(onboardingMode.Value)
            ? OnboardingMode.Manual
            : OnboardingMode.From(onboardingMode.Value);
        CreatedAt = createdAt == default ? DateTimeOffset.UtcNow : createdAt;
        UpdatedAt = updatedAt;
        Courses = courses ?? [];
    }

    public void AddCourse(
        CourseCode courseCode,
        string courseName,
        AcademicQuarter quarter,
        CourseStatus status,
        CourseGrade? grade,
        CreditsTpei credits)
    {
        var course = new PlannedCourse(
            PlannedCourseId.New(),
            Id,
            StudentId,
            courseCode,
            courseName,
            quarter,
            status,
            grade,
            credits);

        Courses.Add(course);
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void ReplaceCourses(List<PlannedCourse> courses)
    {
        Courses.Clear();
        foreach (var course in courses)
        {
            course.BindToPlan(Id, StudentId);
            Courses.Add(course);
        }

        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void CompleteOnboarding(string? authorizationHeader = null)
    {
        if (Id.Value == Guid.Empty)
        {
            throw new ArgumentException("Degree plan identifier is required.", nameof(Id));
        }

        if (StudentId.Value == Guid.Empty)
        {
            throw new ArgumentException("Student identifier is required.", nameof(StudentId));
        }

        if (CreatedAt == default)
        {
            CreatedAt = DateTimeOffset.UtcNow;
        }

        foreach (var course in Courses)
        {
            course.BindToPlan(Id, StudentId);
        }

        var plannedCourses = Courses
            .Where(c => c.Quarter == CurrentQuarter && c.Status == CourseStatus.Planned)
            .Select(c => new PlannedCourseRef(c.CourseCode.Value, c.CourseName))
            .ToList();

        EmittedEvents.Add(new DegreePlanCreated(
            Id.Value,
            StudentId.Value,
            InterdisciplinaryDegree.Value,
            SpecificDegree,
            CurrentQuarter.Value,
            OnboardingMode.Value,
            CreatedAt,
            plannedCourses,
            authorizationHeader));
    }
}
