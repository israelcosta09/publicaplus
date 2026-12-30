using Microsoft.EntityFrameworkCore;
using PublicaPlus.ReviewReminders.Service.Domain.Reminders;
using PublicaPlus.ReviewReminders.Service.Syntactic.Persistence;
using PublicaPlus.SharedKernel.Domain.Identity;
using Testcontainers.PostgreSql;
using Xunit;

namespace PublicaPlus.ReviewReminders.Tests.Integration;

public sealed class ReminderRepositoryTests
{
    [Fact]
    public async Task Repository_ShouldEnforceRowBasedAccessByStudentId()
    {
        await using var container = new PostgreSqlBuilder()
            .WithImage("postgres:17-alpine")
            .WithDatabase("review_reminders_test")
            .WithUsername("postgres")
            .WithPassword("postgres")
            .Build();

        await container.StartAsync();

        var options = new DbContextOptionsBuilder<ReviewRemindersDbContext>()
            .UseNpgsql(container.GetConnectionString())
            .Options;

        await using var dbContext = new ReviewRemindersDbContext(options);
        await dbContext.Database.EnsureCreatedAsync();

        var repository = new ReminderRepository(dbContext);
        var ownerStudentId = StudentId.New();
        var otherStudentId = StudentId.New();

        var reminder = new Reminder(
            ReminderId.New(),
            ownerStudentId,
            "P1 Exam",
            "Study chapters 1 to 4.",
            "Bases Matematicas",
            ReminderType.Exam,
            DateTimeOffset.UtcNow.AddDays(1),
            completed: false,
            createdAt: default,
            updatedAt: null);

        reminder.Launch();
        await repository.AddAsync(reminder);

        var retrievedByOwner = await repository.GetByIdAsync(reminder.Id, ownerStudentId);
        var retrievedByOther = await repository.GetByIdAsync(reminder.Id, otherStudentId);
        var ownerList = await repository.ListByStudentAsync(ownerStudentId, "EXAM", completed: false);
        var otherList = await repository.ListByStudentAsync(otherStudentId);

        Assert.NotNull(retrievedByOwner);
        Assert.Equal(reminder.Id, retrievedByOwner.Id);
        Assert.Equal("Bases Matematicas", retrievedByOwner.CourseName);
        Assert.Equal(ReminderType.Exam, retrievedByOwner.Type);
        Assert.Null(retrievedByOther);
        Assert.Single(ownerList);
        Assert.Empty(otherList);
    }
}
