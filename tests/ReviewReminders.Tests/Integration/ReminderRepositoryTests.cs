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
    public async Task AddAndGetById_ShouldPersistAndRetrieveReminderInPostgreSql()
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
        var reminder = Reminder.Create(
            StudentId.New(),
            "Portuguese Mock Exam",
            "Solve 30 Cebraspe exam questions.",
            ReminderType.MockExam,
            DateTimeOffset.UtcNow.AddDays(1));

        await repository.AddAsync(reminder);

        var retrieved = await repository.GetByIdAsync(reminder.Id);

        Assert.NotNull(retrieved);
        Assert.Equal(reminder.Id, retrieved.Id);
        Assert.Equal(reminder.Title, retrieved.Title);
        Assert.Equal(ReminderType.MockExam, retrieved.Type);
    }
}
