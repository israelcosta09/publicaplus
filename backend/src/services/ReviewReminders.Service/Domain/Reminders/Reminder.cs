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

    [StringLength(120, ErrorMessage = "Course name must be at most 120 characters.")]
    public string? CourseName { get; set; }

    public ReminderType Type { get; set; } = ReminderType.Review;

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
        string? description,
        string? courseName,
        ReminderType type,
        DateTimeOffset scheduledFor,
        bool completed,
        DateTimeOffset createdAt,
        DateTimeOffset? updatedAt)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            throw new ArgumentException("Reminder title is required.", nameof(title));
        }

        Id = id;
        StudentId = studentId;
        Title = title.Trim();
        Description = description?.Trim() ?? string.Empty;
        CourseName = string.IsNullOrWhiteSpace(courseName) ? null : courseName.Trim();
        Type = string.IsNullOrWhiteSpace(type.Code) ? ReminderType.Review : ReminderType.From(type.Code);
        ScheduledFor = scheduledFor;
        Completed = completed;
        CreatedAt = createdAt == default ? DateTimeOffset.UtcNow : createdAt;
        UpdatedAt = updatedAt;
    }

    public void Launch()
    {
        if (Id.Value == Guid.Empty)
        {
            throw new ArgumentException("Reminder identifier is required.", nameof(Id));
        }

        if (StudentId.Value == Guid.Empty)
        {
            throw new ArgumentException("Student identifier is required.", nameof(StudentId));
        }

        if (CreatedAt == default)
        {
            CreatedAt = DateTimeOffset.UtcNow;
        }

        EmittedEvents.Add(new ReminderCreated(
            Id,
            StudentId,
            Title,
            Type,
            ScheduledFor,
            CreatedAt));
    }

    public void Update(
        string title,
        string? description,
        string? courseName,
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
        CourseName = string.IsNullOrWhiteSpace(courseName) ? null : courseName.Trim();
        Type = ReminderType.From(type.Code);
        ScheduledFor = scheduledFor;
        Completed = completed;
        UpdatedAt = DateTimeOffset.UtcNow;
    }
}
