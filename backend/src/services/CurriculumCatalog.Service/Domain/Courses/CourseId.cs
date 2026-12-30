using PublicaPlus.SharedKernel.Domain.Attributes;

namespace PublicaPlus.CurriculumCatalog.Service.Domain.Courses;

[ValueObject]
public readonly record struct CourseId(Guid Value)
{
    public static CourseId New() => new(Guid.NewGuid());

    public static CourseId From(Guid value)
    {
        if (value == Guid.Empty)
        {
            throw new ArgumentException("Course identifier cannot be empty.", nameof(value));
        }

        return new CourseId(value);
    }

    public static bool TryParse(string? text, out CourseId id)
    {
        if (Guid.TryParse(text, out var guid) && guid != Guid.Empty)
        {
            id = new CourseId(guid);
            return true;
        }

        id = default;
        return false;
    }

    public override string ToString() => Value.ToString();
}
