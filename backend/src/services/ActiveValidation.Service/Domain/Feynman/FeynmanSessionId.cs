using PublicaPlus.SharedKernel.Domain.Attributes;

namespace PublicaPlus.ActiveValidation.Service.Domain.Feynman;

[ValueObject]
public readonly record struct FeynmanSessionId(Guid Value)
{
    public static FeynmanSessionId New() => new(Guid.NewGuid());

    public static FeynmanSessionId From(Guid value)
    {
        if (value == Guid.Empty)
        {
            throw new ArgumentException("Feynman session identifier cannot be empty.", nameof(value));
        }

        return new FeynmanSessionId(value);
    }

    public static bool TryParse(string? text, out FeynmanSessionId id)
    {
        if (Guid.TryParse(text, out var guid) && guid != Guid.Empty)
        {
            id = new FeynmanSessionId(guid);
            return true;
        }

        id = default;
        return false;
    }

    public override string ToString() => Value.ToString();
}
