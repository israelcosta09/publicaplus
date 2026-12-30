using System.Text.RegularExpressions;
using PublicaPlus.SharedKernel.Domain.Attributes;

namespace PublicaPlus.DegreePlanning.Service.Domain.Planning;

[ValueObject]
public readonly record struct AcademicQuarter(string Value)
{
    public static readonly Regex QuarterPattern = new(@"^\d{4}\.[1-3]$", RegexOptions.Compiled);

    public static AcademicQuarter From(string value)
    {
        var normalized = value?.Trim() ?? string.Empty;
        if (!QuarterPattern.IsMatch(normalized))
        {
            throw new ArgumentException(
                $"Invalid academic quarter '{value}'. Expected format YYYY.Q (e.g., 2026.2).",
                nameof(value));
        }

        return new AcademicQuarter(normalized);
    }

    public AcademicQuarter Next()
    {
        var parts = Value.Split('.');
        var year = int.Parse(parts[0]);
        var quarter = int.Parse(parts[1]);

        return quarter == 3
            ? new AcademicQuarter($"{year + 1}.1")
            : new AcademicQuarter($"{year}.{quarter + 1}");
    }

    public AcademicQuarter Previous()
    {
        var parts = Value.Split('.');
        var year = int.Parse(parts[0]);
        var quarter = int.Parse(parts[1]);

        return quarter == 1
            ? new AcademicQuarter($"{year - 1}.3")
            : new AcademicQuarter($"{year}.{quarter - 1}");
    }

    public int ToSortableNumber()
    {
        var parts = Value.Split('.');
        return (int.Parse(parts[0]) * 10) + int.Parse(parts[1]);
    }

    public override string ToString() => Value;
}
