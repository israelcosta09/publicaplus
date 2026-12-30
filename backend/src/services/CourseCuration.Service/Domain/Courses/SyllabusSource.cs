using PublicaPlus.SharedKernel.Domain.Attributes;

namespace PublicaPlus.CourseCuration.Service.Domain.Courses;

[ValueObject]
public readonly record struct SyllabusSource(string Code)
{
    public static readonly SyllabusSource Manual = new("MANUAL");
    public static readonly SyllabusSource Text = new("TEXT");
    public static readonly SyllabusSource Pdf = new("PDF");
    public static readonly SyllabusSource Ai = new("AI");

    public static readonly HashSet<string> AllowedCodes = new(StringComparer.OrdinalIgnoreCase)
    {
        Manual.Code,
        Text.Code,
        Pdf.Code,
        Ai.Code
    };

    public static SyllabusSource From(string code)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            throw new ArgumentException("Syllabus source is required.", nameof(code));
        }

        var normalized = code.Trim().ToUpperInvariant();
        if (!AllowedCodes.Contains(normalized))
        {
            throw new ArgumentException($"Invalid syllabus source: '{code}'.", nameof(code));
        }

        return new SyllabusSource(normalized);
    }

    public override string ToString() => Code;
}
