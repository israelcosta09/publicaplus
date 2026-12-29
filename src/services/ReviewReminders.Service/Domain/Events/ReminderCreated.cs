using PublicaPlus.ReviewReminders.Service.Domain.Reminders;
using PublicaPlus.SharedKernel.Domain.Identity;

namespace PublicaPlus.ReviewReminders.Service.Domain.Events;

public sealed record ReminderCreated(
    ReminderId ReminderId,
    StudentId StudentId,
    string Title,
    ReminderType Type,
    DateTimeOffset ScheduledFor,
    DateTimeOffset OccurredAt);
