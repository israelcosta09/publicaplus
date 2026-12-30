using PublicaPlus.SharedKernel.Domain.Attributes;

namespace PublicaPlus.DocumentManagement.Service.Domain.Documents;

[ValueObject]
public readonly record struct DocumentCategory(string Value)
{
    public static readonly DocumentCategory SigaaTranscript = new("SIGAA_TRANSCRIPT");
    public static readonly DocumentCategory Syllabus = new("SYLLABUS");
    public static readonly DocumentCategory ExerciseList = new("EXERCISE_LIST");
    public static readonly DocumentCategory CanvasSnapshot = new("CANVAS_SNAPSHOT");

    public static DocumentCategory From(string? value)
    {
        if (!TryParse(value, out var category))
        {
            throw new ArgumentException(
                $"Invalid document category '{value}'. Expected SIGAA_TRANSCRIPT, SYLLABUS, EXERCISE_LIST, or CANVAS_SNAPSHOT.",
                nameof(value));
        }

        return category;
    }

    public static bool TryParse(string? value, out DocumentCategory category)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            category = default;
            return false;
        }

        var normalized = value.Trim().ToUpperInvariant();
        switch (normalized)
        {
            case "SIGAA_TRANSCRIPT":
                category = SigaaTranscript;
                return true;
            case "SYLLABUS":
                category = Syllabus;
                return true;
            case "EXERCISE_LIST":
                category = ExerciseList;
                return true;
            case "CANVAS_SNAPSHOT":
                category = CanvasSnapshot;
                return true;
            default:
                category = default;
                return false;
        }
    }

    public override string ToString() => Value;
}
