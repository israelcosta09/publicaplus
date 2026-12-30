using PublicaPlus.SharedKernel.Domain.Attributes;

namespace PublicaPlus.DegreePlanning.Service.Domain.Planning;

[ValueObject]
public readonly record struct DegreePlanId(Guid Value)
{
    public static DegreePlanId New() => new(Guid.NewGuid());

    public static DegreePlanId From(Guid value)
    {
        if (value == Guid.Empty)
        {
            throw new ArgumentException("Degree plan identifier cannot be empty.", nameof(value));
        }

        return new DegreePlanId(value);
    }

    public static bool TryParse(string? raw, out DegreePlanId id)
    {
        if (Guid.TryParse(raw, out var parsed) && parsed != Guid.Empty)
        {
            id = new DegreePlanId(parsed);
            return true;
        }

        id = default;
        return false;
    }

    public override string ToString() => Value.ToString();
}
