using PublicaPlus.ReviewReminders.Service.Domain.Reminders;
using PublicaPlus.SharedKernel.Domain.Identity;
using Xunit;

namespace PublicaPlus.ReviewReminders.Tests.Unit;

public sealed class ReminderTests
{
    [Fact]
    public void Create_ShouldGenerateValidReminderAndEmitReminderCreatedEvent()
    {
        var studentId = StudentId.New();
        var scheduledFor = DateTimeOffset.UtcNow.AddDays(2);

        var reminder = Reminder.Create(
            studentId,
            "Review Administrative Law",
            "Administrative acts and powers of Public Administration.",
            ReminderType.SpacedRepetition,
            scheduledFor);

        Assert.NotEqual(Guid.Empty, reminder.Id.Value);
        Assert.Equal(studentId, reminder.StudentId);
        Assert.Equal("Review Administrative Law", reminder.Title);
        Assert.Equal(ReminderType.SpacedRepetition, reminder.Type);
        Assert.False(reminder.Completed);
        Assert.Single(reminder.EmittedEvents);
        Assert.Equal(reminder.Id, reminder.EmittedEvents[0].ReminderId);
    }
}
