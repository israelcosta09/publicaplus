using PublicaPlus.SharedKernel.Domain.Attributes;

namespace PublicaPlus.CurriculumCatalog.Service.Domain.Courses;

[AggregateRoot]
public sealed class CatalogCourse
{
    public CourseId Id { get; private set; }
    public CourseCode Code { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public CourseCategory Category { get; private set; }
    public CreditsTpei Credits { get; private set; }
    public bool OfferedQ1 { get; private set; }
    public bool OfferedQ2 { get; private set; }
    public bool OfferedQ3 { get; private set; }
    public short? ReallocationPriority { get; private set; }
    public string? CourseClassifications { get; private set; }
    public string? Syllabus { get; private set; }

    private CatalogCourse() { }

    public CatalogCourse(
        CourseId id,
        CourseCode code,
        string name,
        CourseCategory category,
        CreditsTpei credits,
        bool offeredQ1,
        bool offeredQ2,
        bool offeredQ3,
        short? reallocationPriority = null,
        string? courseClassifications = null,
        string? syllabus = null)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Course name is required.", nameof(name));
        }

        Id = id;
        Code = code;
        Name = name.Trim();
        Category = category;
        Credits = credits;
        OfferedQ1 = offeredQ1;
        OfferedQ2 = offeredQ2;
        OfferedQ3 = offeredQ3;
        ReallocationPriority = reallocationPriority;
        CourseClassifications = string.IsNullOrWhiteSpace(courseClassifications) ? null : courseClassifications.Trim();
        Syllabus = string.IsNullOrWhiteSpace(syllabus) ? null : syllabus.Trim();
    }
}
