using PublicaPlus.SharedKernel.Domain.Attributes;

namespace PublicaPlus.DegreePlanning.Service.Domain.Planning;

[ValueObject]
public readonly record struct CourseStatus(string Value)
{
    public static readonly CourseStatus Planned = new("PLANNED");
    public static readonly CourseStatus Completed = new("COMPLETED");
    public static readonly CourseStatus Failed = new("FAILED");
    public static readonly CourseStatus Cancelled = new("CANCELLED");

    public static CourseStatus From(string value)
    {
        var normalized = value?.Trim().ToUpperInvariant() ?? string.Empty;
        return normalized switch
        {
            "PLANNED" => Planned,
            "COMPLETED" => Completed,
            "FAILED" => Failed,
            "CANCELLED" => Cancelled,
            _ => throw new ArgumentException(
                $"Invalid course status '{value}'. Allowed values: PLANNED, COMPLETED, FAILED, CANCELLED.",
                nameof(value))
        };
    }

    public override string ToString() => Value;
}
