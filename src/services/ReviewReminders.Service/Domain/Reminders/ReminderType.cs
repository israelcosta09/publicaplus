using PublicaPlus.SharedKernel.Domain.Attributes;

namespace PublicaPlus.ReviewReminders.Service.Domain.Reminders;

[ValueObject]
public readonly record struct ReminderType(string Code)
{
    public static readonly ReminderType SpacedRepetition = new("SPACED_REPETITION");
    public static readonly ReminderType MockExam = new("MOCK_EXAM");
    public static readonly ReminderType Reading = new("READING");

    public static readonly HashSet<string> AllowedCodes = new(StringComparer.OrdinalIgnoreCase)
    {
        SpacedRepetition.Code,
        MockExam.Code,
        Reading.Code
    };

    public static ReminderType From(string code)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            throw new ArgumentException("Reminder type is required.", nameof(code));
        }

        var normalized = code.Trim().ToUpperInvariant();
        if (!AllowedCodes.Contains(normalized))
        {
            throw new ArgumentException($"Invalid reminder type: '{code}'.", nameof(code));
        }

        return new ReminderType(normalized);
    }

    public override string ToString() => Code;
}
