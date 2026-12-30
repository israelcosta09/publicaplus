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

    public override string ToString() => Value;
}
