using System.Reflection;
using DbUp;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using PublicaPlus.ReviewReminders.Service.Application.Controllers;
using PublicaPlus.ReviewReminders.Service.Domain.Reminders;
using PublicaPlus.ReviewReminders.Service.Syntactic.Persistence;
using PublicaPlus.SharedKernel.Application.Identity;
using PublicaPlus.SharedKernel.Domain.Identity;
using PublicaPlus.SharedKernel.Syntactic.Persistence;
using Testcontainers.PostgreSql;
using Xunit;

namespace PublicaPlus.ReviewReminders.Tests.Integration;

public sealed class RemindersControllerTests : IAsyncLifetime
{
    private PostgreSqlContainer _container = null!;
    private string _appConnectionString = null!;

    public async Task InitializeAsync()
    {
        _container = new PostgreSqlBuilder()
            .WithImage("postgres:17-alpine")
            .WithDatabase("review_reminders_ctrl_test")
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
    public async Task RemindersController_ShouldPerformCrudAndEnforceRls()
    {
        var studentA = StudentId.New();
        var studentB = StudentId.New();
        var reminderId = ReminderId.New();

        // 1. Create, GetById, List, Update as Student A
        await using (var dbContextA = CreateDbContext(studentA))
        {
            var controllerA = new RemindersController(new ReminderRepository(dbContextA));

            var reminder = new Reminder(
                reminderId,
                studentA,
                "P1 Exam",
                "Review limits and derivatives.",
                "Bases Matematicas",
                ReminderType.Exam,
                DateTimeOffset.UtcNow.AddDays(2),
                completed: false,
                createdAt: default,
                updatedAt: null);

            var createResult = await controllerA.CreateAsync(reminder, CancellationToken.None);
            var created = Assert.IsType<CreatedResult>(createResult.Result);
            Assert.Equal($"/api/v1/reminders/{reminderId.Value}", created.Location);
            var createdReminder = Assert.IsType<Reminder>(created.Value);
            Assert.Equal(reminderId, createdReminder.Id);

            var getResult = await controllerA.GetByIdAsync(reminderId.Value, CancellationToken.None);
            var okGet = Assert.IsType<OkObjectResult>(getResult.Result);
            var fetched = Assert.IsType<Reminder>(okGet.Value);
            Assert.Equal("P1 Exam", fetched.Title);

            var listFilteredResult = await controllerA.ListAsync("EXAM", completed: false, CancellationToken.None);
            var okList = Assert.IsType<OkObjectResult>(listFilteredResult.Result);
            var listed = Assert.IsAssignableFrom<IReadOnlyList<Reminder>>(okList.Value);
            Assert.Single(listed);

            var updatedPayload = new Reminder(
                reminderId,
                studentA,
                "P1 Exam Updated",
                "Review chapters 1 to 5.",
                "Bases Matematicas",
                ReminderType.Exam,
                DateTimeOffset.UtcNow.AddDays(3),
                completed: true,
                createdAt: fetched.CreatedAt,
                updatedAt: DateTimeOffset.UtcNow);

            var updateResult = await controllerA.UpdateAsync(reminderId.Value, updatedPayload, CancellationToken.None);
            var okUpdate = Assert.IsType<OkObjectResult>(updateResult.Result);
            var updated = Assert.IsType<Reminder>(okUpdate.Value);
            Assert.Equal("P1 Exam Updated", updated.Title);
            Assert.True(updated.Completed);
        }

        // 2. Verify RLS isolation for Student B
        await using (var dbContextB = CreateDbContext(studentB))
        {
            var controllerB = new RemindersController(new ReminderRepository(dbContextB));

            var listB = await controllerB.ListAsync(null, null, CancellationToken.None);
            var okListB = Assert.IsType<OkObjectResult>(listB.Result);
            var itemsB = Assert.IsAssignableFrom<IReadOnlyList<Reminder>>(okListB.Value);
            Assert.Empty(itemsB);

            var getB = await controllerB.GetByIdAsync(reminderId.Value, CancellationToken.None);
            Assert.IsType<NotFoundResult>(getB.Result);

            var hijackPayload = new Reminder(
                reminderId,
                studentB,
                "Hijacked",
                "Should not update",
                "Other Course",
                ReminderType.Exam,
                DateTimeOffset.UtcNow.AddDays(1),
                completed: false,
                createdAt: DateTimeOffset.UtcNow,
                updatedAt: DateTimeOffset.UtcNow);

            var updateB = await controllerB.UpdateAsync(reminderId.Value, hijackPayload, CancellationToken.None);
            Assert.IsType<NotFoundResult>(updateB.Result);

            var deleteB = await controllerB.DeleteAsync(reminderId.Value, CancellationToken.None);
            Assert.IsType<NotFoundResult>(deleteB);
        }

        // 3. Delete by owner (Student A)
        await using (var dbContextA = CreateDbContext(studentA))
        {
            var controllerA = new RemindersController(new ReminderRepository(dbContextA));

            var deleteResult = await controllerA.DeleteAsync(reminderId.Value, CancellationToken.None);
            Assert.IsType<NoContentResult>(deleteResult);

            var deleteAgain = await controllerA.DeleteAsync(reminderId.Value, CancellationToken.None);
            Assert.IsType<NotFoundResult>(deleteAgain);

            var getAfterDelete = await controllerA.GetByIdAsync(reminderId.Value, CancellationToken.None);
            Assert.IsType<NotFoundResult>(getAfterDelete.Result);
        }
    }
}
