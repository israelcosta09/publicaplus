using PublicaPlus.SharedKernel.Domain.Attributes;

namespace PublicaPlus.ReviewReminders.Service.Domain.Reminders;

[ValueObject]
public readonly record struct ReminderType(string Code)
{
    public static readonly ReminderType Exam = new("EXAM");
    public static readonly ReminderType Review = new("REVIEW");
    public static readonly ReminderType Delivery = new("DELIVERY");
    public static readonly ReminderType List = new("LIST");

    public static readonly HashSet<string> AllowedCodes = new(StringComparer.OrdinalIgnoreCase)
    {
        Exam.Code,
        Review.Code,
        Delivery.Code,
        List.Code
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
