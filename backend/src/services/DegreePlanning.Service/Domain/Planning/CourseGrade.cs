using PublicaPlus.SharedKernel.Domain.Attributes;

namespace PublicaPlus.DegreePlanning.Service.Domain.Planning;

[ValueObject]
public readonly record struct CourseGrade(string Value)
{
    public static readonly CourseGrade A = new("A");
    public static readonly CourseGrade B = new("B");
    public static readonly CourseGrade C = new("C");
    public static readonly CourseGrade D = new("D");
    public static readonly CourseGrade F = new("F");
    public static readonly CourseGrade O = new("O");

    public static CourseGrade From(string value)
    {
        var normalized = value?.Trim().ToUpperInvariant() ?? string.Empty;
        return normalized switch
        {
            "A" => A,
            "B" => B,
            "C" => C,
            "D" => D,
            "F" => F,
            "O" => O,
            _ => throw new ArgumentException(
                $"Invalid course grade '{value}'. Allowed values: A, B, C, D, F, O.",
                nameof(value))
        };
    }

    public decimal ToNumericPoints() => Value switch
    {
        "A" => 4.0m,
        "B" => 3.0m,
        "C" => 2.0m,
        "D" => 1.0m,
        "F" => 0.0m,
        "O" => 0.0m,
        _ => 0.0m
    };

    public override string ToString() => Value;
}
