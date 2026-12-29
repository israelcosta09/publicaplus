using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using PublicaPlus.ReviewReminders.Service.Domain.Events;
using PublicaPlus.SharedKernel.Domain.Attributes;
using PublicaPlus.SharedKernel.Domain.Identity;

namespace PublicaPlus.ReviewReminders.Service.Domain.Reminders;

[AggregateRoot]
public sealed class Reminder
{
    public ReminderId Id { get; set; }

    public StudentId StudentId { get; set; }

    [Required(ErrorMessage = "Reminder title is required.")]
    [StringLength(200, MinimumLength = 3, ErrorMessage = "Title must be between 3 and 200 characters.")]
    public string Title { get; set; } = string.Empty;

    [StringLength(1000, ErrorMessage = "Description must be at most 1000 characters.")]
    public string Description { get; set; } = string.Empty;

    public ReminderType Type { get; set; } = ReminderType.SpacedRepetition;

    public DateTimeOffset ScheduledFor { get; set; }

    public bool Completed { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset? UpdatedAt { get; set; }

    public List<ReminderCreated> EmittedEvents { get; } = [];

    private Reminder()
    {
    }

    [JsonConstructor]
    public Reminder(
        ReminderId id,
        StudentId studentId,
        string title,
        string description,
        ReminderType type,
        DateTimeOffset scheduledFor,
        bool completed,
        DateTimeOffset createdAt,
        DateTimeOffset? updatedAt)
    {
        Id = id;
        StudentId = studentId;
        Title = title ?? string.Empty;
        Description = description ?? string.Empty;
        Type = string.IsNullOrWhiteSpace(type.Code) ? ReminderType.SpacedRepetition : type;
        ScheduledFor = scheduledFor;
        Completed = completed;
        CreatedAt = createdAt;
        UpdatedAt = updatedAt;
    }

    public static Reminder Create(
        StudentId studentId,
        string title,
        string description,
        ReminderType type,
        DateTimeOffset scheduledFor)
    {
        if (studentId.Value == Guid.Empty)
        {
            throw new ArgumentException("Student identifier is required.", nameof(studentId));
        }

        if (string.IsNullOrWhiteSpace(title))
        {
            throw new ArgumentException("Reminder title is required.", nameof(title));
        }

        var now = DateTimeOffset.UtcNow;
        var reminder = new Reminder
        {
            Id = ReminderId.New(),
            StudentId = studentId,
            Title = title.Trim(),
            Description = description?.Trim() ?? string.Empty,
            Type = ReminderType.From(type.Code),
            ScheduledFor = scheduledFor,
            Completed = false,
            CreatedAt = now
        };

        reminder.EmittedEvents.Add(new ReminderCreated(
            reminder.Id,
            reminder.StudentId,
            reminder.Title,
            reminder.Type,
            reminder.ScheduledFor,
            now));

        return reminder;
    }

    public void Update(
        string title,
        string description,
        ReminderType type,
        DateTimeOffset scheduledFor,
        bool completed)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            throw new ArgumentException("Reminder title is required.", nameof(title));
        }

        Title = title.Trim();
        Description = description?.Trim() ?? string.Empty;
        Type = ReminderType.From(type.Code);
        ScheduledFor = scheduledFor;
        Completed = completed;
        UpdatedAt = DateTimeOffset.UtcNow;
    }
}
