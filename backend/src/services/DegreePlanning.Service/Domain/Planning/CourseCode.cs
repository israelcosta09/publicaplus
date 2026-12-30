using System.Text.RegularExpressions;
using PublicaPlus.SharedKernel.Domain.Attributes;

namespace PublicaPlus.DegreePlanning.Service.Domain.Planning;

[ValueObject]
public readonly record struct CourseCode(string Value)
{
    public static readonly Regex CodePattern = new(@"^[A-Z]{3,4}\d{4}-\d{2}$", RegexOptions.Compiled);

    public static CourseCode From(string value)
    {
        var normalized = value?.Trim().ToUpperInvariant() ?? string.Empty;
        if (!CodePattern.IsMatch(normalized))
        {
            throw new ArgumentException(
                $"Invalid course code '{value}'. Expected UFABC code format like BCM0505-15.",
                nameof(value));
        }

        return new CourseCode(normalized);
    }

    public override string ToString() => Value;
}
