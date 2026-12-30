using PublicaPlus.SharedKernel.Domain.Attributes;

namespace PublicaPlus.CurriculumCatalog.Service.Domain.Courses;

[ValueObject]
public readonly record struct CourseCode
{
    public string Value { get; }

    public CourseCode(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("Course code is required.", nameof(value));
        }

        Value = value.Trim().ToUpperInvariant();
    }

    public static CourseCode From(string value) => new(value);

    public override string ToString() => Value;
}
