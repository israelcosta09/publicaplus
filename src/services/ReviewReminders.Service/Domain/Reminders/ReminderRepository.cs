using Microsoft.EntityFrameworkCore;
using PublicaPlus.ReviewReminders.Service.Syntactic.Persistence;

namespace PublicaPlus.ReviewReminders.Service.Domain.Reminders;

public sealed class ReminderRepository(ReviewRemindersDbContext dbContext)
{
    public async Task<Reminder?> GetByIdAsync(ReminderId id, CancellationToken cancellationToken = default)
        => await dbContext.Reminders
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

    public async Task AddAsync(Reminder reminder, CancellationToken cancellationToken = default)
    {
        await dbContext.Reminders.AddAsync(reminder, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> UpdateAsync(Reminder reminder, CancellationToken cancellationToken = default)
    {
        var existing = await dbContext.Reminders
            .FirstOrDefaultAsync(r => r.Id == reminder.Id, cancellationToken);

        if (existing is null)
        {
            return false;
        }

        existing.Update(
            reminder.Title,
            reminder.Description,
            reminder.Type,
            reminder.ScheduledFor,
            reminder.Completed);

        await dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }
}
