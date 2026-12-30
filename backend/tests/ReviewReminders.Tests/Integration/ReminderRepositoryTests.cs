using Microsoft.EntityFrameworkCore;
using PublicaPlus.ReviewReminders.Service.Domain.Reminders;
using PublicaPlus.ReviewReminders.Service.Syntactic.Persistence;
using PublicaPlus.SharedKernel.Application.Identity;
using PublicaPlus.SharedKernel.Domain.Identity;
using PublicaPlus.SharedKernel.Syntactic.Persistence;
using Testcontainers.PostgreSql;
using Xunit;

namespace PublicaPlus.ReviewReminders.Tests.Integration;

public sealed class ReminderRepositoryTests
{
    [Fact]
    public async Task Repository_ShouldEnforceRowLevelSecurityByStudentId()
    {
        await using var container = new PostgreSqlBuilder()
            .WithImage("postgres:17-alpine")
            .WithDatabase("review_reminders_test")
            .WithUsername("postgres")
            .WithPassword("postgres")
            .Build();

        await container.StartAsync();

        var ownerStudentId = StudentId.New();
        var otherStudentId = StudentId.New();

        var setupOptions = new DbContextOptionsBuilder<ReviewRemindersDbContext>()
            .UseNpgsql(container.GetConnectionString())
            .Options;

        await using (var setupContext = new ReviewRemindersDbContext(setupOptions))
        {
            await setupContext.Database.EnsureCreatedAsync();
            await setupContext.Database.ExecuteSqlRawAsync("""
                ALTER TABLE reminders ENABLE ROW LEVEL SECURITY;
                ALTER TABLE reminders FORCE ROW LEVEL SECURITY;
                CREATE POLICY reminders_student_isolation ON reminders
                    USING (student_id = current_setting('app.current_student_id', true)::uuid)
                    WITH CHECK (student_id = current_setting('app.current_student_id', true)::uuid);
                """);
        }

        var ownerContext = new StudentContext { CurrentStudentId = ownerStudentId };
        var ownerOptions = new DbContextOptionsBuilder<ReviewRemindersDbContext>()
            .UseNpgsql(container.GetConnectionString())
            .AddInterceptors(new PostgresRlsConnectionInterceptor(ownerContext))
            .Options;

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

        await using (var ownerDbContext = new ReviewRemindersDbContext(ownerOptions))
        {
            var ownerRepository = new ReminderRepository(ownerDbContext);
            await ownerRepository.AddAsync(reminder);

            var retrievedByOwner = await ownerRepository.GetByIdAsync(reminder.Id);
            var ownerList = await ownerRepository.ListAsync("EXAM", completed: false);

            Assert.NotNull(retrievedByOwner);
            Assert.Equal(reminder.Id, retrievedByOwner.Id);
            Assert.Equal("Bases Matematicas", retrievedByOwner.CourseName);
            Assert.Equal(ReminderType.Exam, retrievedByOwner.Type);
            Assert.Single(ownerList);
        }

        var otherContext = new StudentContext { CurrentStudentId = otherStudentId };
        var otherOptions = new DbContextOptionsBuilder<ReviewRemindersDbContext>()
            .UseNpgsql(container.GetConnectionString())
            .AddInterceptors(new PostgresRlsConnectionInterceptor(otherContext))
            .Options;

        await using (var otherDbContext = new ReviewRemindersDbContext(otherOptions))
        {
            var otherRepository = new ReminderRepository(otherDbContext);
            var retrievedByOther = await otherRepository.GetByIdAsync(reminder.Id);
            var otherList = await otherRepository.ListAsync();

            Assert.Null(retrievedByOther);
            Assert.Empty(otherList);
        }
    }
}
