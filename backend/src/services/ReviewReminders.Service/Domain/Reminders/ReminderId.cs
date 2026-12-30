using PublicaPlus.SharedKernel.Domain.Attributes;

namespace PublicaPlus.ReviewReminders.Service.Domain.Reminders;

[ValueObject]
public readonly record struct ReminderId(Guid Value)
{
    public static ReminderId New() => new(Guid.NewGuid());

    public static ReminderId From(Guid value)
    {
        if (value == Guid.Empty)
        {
            throw new ArgumentException("Reminder identifier cannot be empty.", nameof(value));
        }

        return new ReminderId(value);
    }

    public static bool TryParse(string? text, out ReminderId id)
    {
        if (Guid.TryParse(text, out var guid) && guid != Guid.Empty)
        {
            id = new ReminderId(guid);
            return true;
        }

        id = default;
        return false;
    }

    public override string ToString() => Value.ToString();
}
