using PublicaPlus.SharedKernel.Domain.Attributes;

namespace PublicaPlus.DegreePlanning.Service.Domain.Planning;

[ValueObject]
public readonly record struct PlannedCourseId(Guid Value)
{
    public static PlannedCourseId New() => new(Guid.NewGuid());

    public static PlannedCourseId From(Guid value)
    {
        if (value == Guid.Empty)
        {
            throw new ArgumentException("Planned course identifier cannot be empty.", nameof(value));
        }

        return new PlannedCourseId(value);
    }

    public static bool TryParse(string? raw, out PlannedCourseId id)
    {
        if (Guid.TryParse(raw, out var parsed) && parsed != Guid.Empty)
        {
            id = new PlannedCourseId(parsed);
            return true;
        }

        id = default;
        return false;
    }

    public override string ToString() => Value.ToString();
}
