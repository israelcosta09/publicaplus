using PublicaPlus.SharedKernel.Domain.Attributes;

namespace PublicaPlus.CourseCuration.Service.Domain.Courses;

[ValueObject]
public readonly record struct CourseConceptId(Guid Value)
{
    public static CourseConceptId New() => new(Guid.NewGuid());

    public static CourseConceptId From(Guid value)
    {
        if (value == Guid.Empty)
        {
            throw new ArgumentException("Course concept identifier cannot be empty.", nameof(value));
        }

        return new CourseConceptId(value);
    }

    public static bool TryParse(string? text, out CourseConceptId id)
    {
        if (Guid.TryParse(text, out var guid) && guid != Guid.Empty)
        {
            id = new CourseConceptId(guid);
            return true;
        }

        id = default;
        return false;
    }

    public override string ToString() => Value.ToString();
}
