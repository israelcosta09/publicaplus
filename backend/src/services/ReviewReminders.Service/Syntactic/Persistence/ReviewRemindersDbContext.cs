using Microsoft.EntityFrameworkCore;
using PublicaPlus.ReviewReminders.Service.Domain.ExamReview;
using PublicaPlus.ReviewReminders.Service.Domain.MindMap;
using PublicaPlus.ReviewReminders.Service.Domain.Reminders;
using PublicaPlus.ReviewReminders.Service.Syntactic.Persistence.Configurations;

namespace PublicaPlus.ReviewReminders.Service.Syntactic.Persistence;

public sealed class ReviewRemindersDbContext(DbContextOptions<ReviewRemindersDbContext> options) : DbContext(options)
{
    public DbSet<Reminder> Reminders => Set<Reminder>();

    public DbSet<MindMapNode> MindMapNodes => Set<MindMapNode>();

    public DbSet<ExamReviewSession> ExamReviewSessions => Set<ExamReviewSession>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfiguration(new ReminderConfiguration());
        modelBuilder.ApplyConfiguration(new MindMapNodeConfiguration());
        modelBuilder.ApplyConfiguration(new ExamReviewSessionConfiguration());
    }
}
