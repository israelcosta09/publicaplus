using PublicaPlus.SharedKernel.Domain.Attributes;

namespace PublicaPlus.DegreePlanning.Service.Domain.Planning;

[ValueObject]
public readonly record struct InterdisciplinaryDegree(string Value)
{
    public static readonly InterdisciplinaryDegree Bct = new("BCT");
    public static readonly InterdisciplinaryDegree Bch = new("BCH");

    public static InterdisciplinaryDegree From(string value)
    {
        var normalized = value?.Trim().ToUpperInvariant() ?? string.Empty;
        return normalized switch
        {
            "BCT" => Bct,
            "BCH" => Bch,
            _ => throw new ArgumentException(
                $"Invalid interdisciplinary degree '{value}'. Allowed values: BCT, BCH.",
                nameof(value))
        };
    }

    public override string ToString() => Value;
}
