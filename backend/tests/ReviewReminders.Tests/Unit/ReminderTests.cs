using System.Text.Json;
using PublicaPlus.ReviewReminders.Service.Domain.Reminders;
using PublicaPlus.SharedKernel.Application.Formatters;
using PublicaPlus.SharedKernel.Domain.Identity;
using Xunit;

namespace PublicaPlus.ReviewReminders.Tests.Unit;

public sealed class ReminderTests
{
    [Fact]
    public void Launch_ShouldEmitReminderCreatedEventForValidReminder()
    {
        var reminderId = ReminderId.New();
        var studentId = StudentId.New();
        var scheduledFor = DateTimeOffset.UtcNow.AddDays(2);

        var reminder = new Reminder(
            reminderId,
            studentId,
            "P1 Calculus Exam",
            "Review derivatives and limits.",
            "Funcoes de Uma Variavel",
            ReminderType.Exam,
            scheduledFor,
            completed: false,
            createdAt: default,
            updatedAt: null);

        reminder.Launch();

        Assert.Equal(reminderId, reminder.Id);
        Assert.Equal(studentId, reminder.StudentId);
        Assert.Equal("P1 Calculus Exam", reminder.Title);
        Assert.Equal("Funcoes de Uma Variavel", reminder.CourseName);
        Assert.Equal(ReminderType.Exam, reminder.Type);
        Assert.False(reminder.Completed);
        Assert.Single(reminder.EmittedEvents);
        Assert.Equal(reminder.Id, reminder.EmittedEvents[0].ReminderId);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_ShouldThrowWhenTitleIsEmptyOrWhitespace(string invalidTitle)
    {
        var exception = Assert.Throws<ArgumentException>(() => new Reminder(
            ReminderId.New(),
            StudentId.New(),
            invalidTitle,
            "Description",
            "Bases Matematicas",
            ReminderType.Review,
            DateTimeOffset.UtcNow.AddDays(1),
            completed: false,
            createdAt: default,
            updatedAt: null));

        Assert.Equal("title", exception.ParamName);
    }

    [Fact]
    public void Launch_ShouldThrowWhenStudentIdIsEmpty()
    {
        var reminder = new Reminder(
            ReminderId.New(),
            new StudentId(Guid.Empty),
            "Submit Lab Report",
            "Upload PDF to Moodle.",
            "Fenomenos Mecanicos",
            ReminderType.Delivery,
            DateTimeOffset.UtcNow.AddDays(1),
            completed: false,
            createdAt: default,
            updatedAt: null);

        var exception = Assert.Throws<ArgumentException>(reminder.Launch);

        Assert.Equal("StudentId", exception.ParamName);
    }

    [Fact]
    public void Update_ShouldModifyFieldsIncludingCourseNameAndSetUpdatedAt()
    {
        var reminder = new Reminder(
            ReminderId.New(),
            StudentId.New(),
            "Initial Title",
            "Initial description.",
            "Bases Computacionais",
            ReminderType.List,
            DateTimeOffset.UtcNow.AddDays(1),
            completed: false,
            createdAt: default,
            updatedAt: null);

        var newSchedule = DateTimeOffset.UtcNow.AddDays(5);

        reminder.Update(
            "Updated Title",
            "Updated description.",
            "Algoritmos e Estruturas de Dados",
            ReminderType.Exam,
            newSchedule,
            completed: true);

        Assert.Equal("Updated Title", reminder.Title);
        Assert.Equal("Updated description.", reminder.Description);
        Assert.Equal("Algoritmos e Estruturas de Dados", reminder.CourseName);
        Assert.Equal(ReminderType.Exam, reminder.Type);
        Assert.Equal(newSchedule, reminder.ScheduledFor);
        Assert.True(reminder.Completed);
        Assert.NotNull(reminder.UpdatedAt);
    }

    [Theory]
    [InlineData("exam", "EXAM")]
    [InlineData("REVIEW", "REVIEW")]
    [InlineData(" delivery ", "DELIVERY")]
    [InlineData("list", "LIST")]
    public void ReminderTypeFrom_ShouldNormalizeValidCode(string input, string expected)
    {
        var reminderType = ReminderType.From(input);

        Assert.Equal(expected, reminderType.Code);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("UNKNOWN_TYPE")]
    public void ReminderTypeFrom_ShouldThrowForInvalidCode(string invalidCode)
    {
        Assert.Throws<ArgumentException>(() => ReminderType.From(invalidCode));
    }

    [Fact]
    public void SingleValueObjectJsonConverter_ShouldSerializeAndDeserializeAsPureScalars()
    {
        var reminder = new Reminder(
            ReminderId.New(),
            StudentId.New(),
            "Exercise List 3",
            "Complete exercises 1 to 10.",
            "Geometria Analitica",
            ReminderType.List,
            DateTimeOffset.UtcNow.AddDays(3),
            completed: false,
            createdAt: DateTimeOffset.UtcNow,
            updatedAt: null);

        var json = JsonSerializer.Serialize(reminder, EntityOutputFormatter.JsonOptions);

        using var doc = JsonDocument.Parse(json);
        Assert.Equal(JsonValueKind.String, doc.RootElement.GetProperty("id").ValueKind);
        Assert.Equal(JsonValueKind.String, doc.RootElement.GetProperty("studentId").ValueKind);
        Assert.Equal("LIST", doc.RootElement.GetProperty("type").GetString());
        Assert.Equal("Geometria Analitica", doc.RootElement.GetProperty("courseName").GetString());

        var deserialized = JsonSerializer.Deserialize<Reminder>(json, EntityInputFormatter.JsonOptions);

        Assert.NotNull(deserialized);
        Assert.Equal(reminder.Id, deserialized.Id);
        Assert.Equal(reminder.StudentId, deserialized.StudentId);
        Assert.Equal(ReminderType.List, deserialized.Type);
        Assert.Equal("Geometria Analitica", deserialized.CourseName);
    }
}
