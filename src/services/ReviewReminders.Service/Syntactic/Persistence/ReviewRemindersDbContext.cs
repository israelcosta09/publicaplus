using Microsoft.EntityFrameworkCore;
using PublicaPlus.ReviewReminders.Service.Domain.Reminders;
using PublicaPlus.ReviewReminders.Service.Syntactic.Persistence.Configurations;

namespace PublicaPlus.ReviewReminders.Service.Syntactic.Persistence;

public sealed class ReviewRemindersDbContext(DbContextOptions<ReviewRemindersDbContext> options) : DbContext(options)
{
    public DbSet<Reminder> Reminders => Set<Reminder>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfiguration(new ReminderConfiguration());
    }
}
