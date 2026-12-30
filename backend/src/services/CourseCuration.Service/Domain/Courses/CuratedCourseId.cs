using PublicaPlus.SharedKernel.Domain.Attributes;

namespace PublicaPlus.CourseCuration.Service.Domain.Courses;

[ValueObject]
public readonly record struct CuratedCourseId(Guid Value)
{
    public static CuratedCourseId New() => new(Guid.NewGuid());

    public static CuratedCourseId From(Guid value)
    {
        if (value == Guid.Empty)
        {
            throw new ArgumentException("Curated course identifier cannot be empty.", nameof(value));
        }

        return new CuratedCourseId(value);
    }

    public static bool TryParse(string? text, out CuratedCourseId id)
    {
        if (Guid.TryParse(text, out var guid) && guid != Guid.Empty)
        {
            id = new CuratedCourseId(guid);
            return true;
        }

        id = default;
        return false;
    }

    public override string ToString() => Value.ToString();
}
