using PublicaPlus.SharedKernel.Domain.Attributes;

namespace PublicaPlus.SharedKernel.Domain.Identity;

[ValueObject]
public readonly record struct StudentId(Guid Value)
{
    public static StudentId New() => new(Guid.NewGuid());

    public static StudentId From(Guid value)
    {
        if (value == Guid.Empty)
        {
            throw new ArgumentException("Student identifier cannot be empty.", nameof(value));
        }

        return new StudentId(value);
    }

    public static bool TryParse(string? text, out StudentId id)
    {
        if (Guid.TryParse(text, out var guid) && guid != Guid.Empty)
        {
            id = new StudentId(guid);
            return true;
        }

        id = default;
        return false;
    }

    public override string ToString() => Value.ToString();
}
