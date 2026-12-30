using System.Reflection;
using DbUp;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using PublicaPlus.ReviewReminders.Service.Domain.Reminders;
using PublicaPlus.ReviewReminders.Service.Syntactic.Persistence;
using PublicaPlus.SharedKernel.Application.Identity;
using PublicaPlus.SharedKernel.Domain.Identity;
using PublicaPlus.SharedKernel.Syntactic.Persistence;
using Testcontainers.PostgreSql;
using Xunit;

namespace PublicaPlus.ReviewReminders.Tests.Integration;

public sealed class ReminderRepositoryTests : IAsyncLifetime
{
    private PostgreSqlContainer _container = null!;
    private string _appConnectionString = null!;

    public async Task InitializeAsync()
    {
        _container = new PostgreSqlBuilder()
            .WithImage("postgres:17-alpine")
            .WithDatabase("review_reminders_test")
            .WithUsername("postgres")
            .WithPassword("postgres")
            .Build();

        await _container.StartAsync();

        var dbUpAssembly = Assembly.Load("PublicaPlus.ReviewReminders.DbUp");
        var upgrader = DeployChanges.To
            .PostgresqlDatabase(_container.GetConnectionString())
            .WithScriptsEmbeddedInAssembly(dbUpAssembly)
            .Build();

        var upgradeResult = upgrader.PerformUpgrade();
        Assert.True(upgradeResult.Successful, upgradeResult.Error?.ToString());

        var builder = new NpgsqlConnectionStringBuilder(_container.GetConnectionString())
        {
            Username = "publicaplus_app",
            Password = "publicaplus_app"
        };
        _appConnectionString = builder.ConnectionString;
    }

    public async Task DisposeAsync()
    {
        await _container.DisposeAsync();
    }

    private ReviewRemindersDbContext CreateDbContext(StudentId studentId)
    {
        var studentContext = new StudentContext { CurrentStudentId = studentId };
        var options = new DbContextOptionsBuilder<ReviewRemindersDbContext>()
            .UseNpgsql(_appConnectionString)
            .AddInterceptors(new PostgresRlsConnectionInterceptor(studentContext))
            .Options;

        return new ReviewRemindersDbContext(options);
    }

    [Fact]
    public async Task Repository_ShouldEnforceRowLevelSecurityByStudentId()
    {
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

        await using (var ownerDbContext = CreateDbContext(ownerStudentId))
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

        await using (var otherDbContext = CreateDbContext(otherStudentId))
        {
            var otherRepository = new ReminderRepository(otherDbContext);
            var retrievedByOther = await otherRepository.GetByIdAsync(reminder.Id);
            var otherList = await otherRepository.ListAsync();

            Assert.Null(retrievedByOther);
            Assert.Empty(otherList);
        }
    }
}
