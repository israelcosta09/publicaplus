using Microsoft.EntityFrameworkCore;
using PublicaPlus.ReviewReminders.Service.Syntactic.Persistence;
using PublicaPlus.SharedKernel.Domain.Identity;

namespace PublicaPlus.ReviewReminders.Service.Domain.Reminders;

public sealed class ReminderRepository(ReviewRemindersDbContext dbContext)
{
    public async Task<Reminder?> GetByIdAsync(
        ReminderId id,
        StudentId studentId,
        CancellationToken cancellationToken = default)
        => await dbContext.Reminders
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == id && r.StudentId == studentId, cancellationToken);

    public async Task<IReadOnlyList<Reminder>> ListByStudentAsync(
        StudentId studentId,
        string? typeCode = null,
        bool? completed = null,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Reminders
            .AsNoTracking()
            .Where(r => r.StudentId == studentId);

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

    public async Task<bool> UpdateAsync(
        Reminder reminder,
        StudentId studentId,
        CancellationToken cancellationToken = default)
    {
        var existing = await dbContext.Reminders
            .FirstOrDefaultAsync(r => r.Id == reminder.Id && r.StudentId == studentId, cancellationToken);

        if (existing is null)
        {
            return false;
        }

        existing.Update(
            reminder.Title,
            reminder.Description,
            reminder.CourseName,
            reminder.Type,
            reminder.ScheduledFor,
            reminder.Completed);

        await dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> DeleteAsync(
        ReminderId id,
        StudentId studentId,
        CancellationToken cancellationToken = default)
    {
        var existing = await dbContext.Reminders
            .FirstOrDefaultAsync(r => r.Id == id && r.StudentId == studentId, cancellationToken);

        if (existing is null)
        {
            return false;
        }

        dbContext.Reminders.Remove(existing);
        await dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }
}
