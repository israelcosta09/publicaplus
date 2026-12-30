using Microsoft.EntityFrameworkCore;
using PublicaPlus.ReviewReminders.Service.Syntactic.Persistence;
using PublicaPlus.SharedKernel.Domain.Results;

namespace PublicaPlus.ReviewReminders.Service.Domain.Reminders;

public sealed class ReminderRepository(ReviewRemindersDbContext dbContext)
{
    public async Task<Reminder?> GetByIdAsync(
        ReminderId id,
        CancellationToken cancellationToken = default)
        => await dbContext.Reminders
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Reminder>> ListAsync(
        string? typeCode = null,
        bool? completed = null,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Reminders.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(typeCode))
        {
            var reminderType = ReminderType.From(typeCode);
            query = query.Where(r => r.Type == reminderType);
        }

        if (completed.HasValue)
        {
            query = query.Where(r => r.Completed == completed.Value);
        }

        return await query
            .OrderBy(r => r.ScheduledFor)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(Reminder reminder, CancellationToken cancellationToken = default)
    {
        await dbContext.Reminders.AddAsync(reminder, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<Result> UpdateAsync(
        Reminder reminder,
        CancellationToken cancellationToken = default)
    {
        var existing = await dbContext.Reminders
            .FirstOrDefaultAsync(r => r.Id == reminder.Id, cancellationToken);

        if (existing is null)
        {
            return Result.NotFound($"Reminder '{reminder.Id}' was not found.");
        }

        existing.Update(
            reminder.Title,
            reminder.Description,
            reminder.CourseName,
            reminder.Type,
            reminder.ScheduledFor,
            reminder.Completed);

        await dbContext.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    public async Task<Result> DeleteAsync(
        ReminderId id,
        CancellationToken cancellationToken = default)
    {
        var existing = await dbContext.Reminders
            .FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

        if (existing is null)
        {
            return Result.NotFound($"Reminder '{id}' was not found.");
        }

        dbContext.Reminders.Remove(existing);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
