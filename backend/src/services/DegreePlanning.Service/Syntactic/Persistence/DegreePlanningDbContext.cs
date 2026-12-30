using Microsoft.EntityFrameworkCore;
using PublicaPlus.DegreePlanning.Service.Domain.Planning;

namespace PublicaPlus.DegreePlanning.Service.Syntactic.Persistence;

public sealed class DegreePlanningDbContext(DbContextOptions<DegreePlanningDbContext> options)
    : DbContext(options)
{
    public DbSet<DegreePlan> DegreePlans => Set<DegreePlan>();

    public DbSet<PlannedCourse> PlannedCourses => Set<PlannedCourse>();

    public DbSet<AdjustmentHistoryEntry> AdjustmentHistoryEntries => Set<AdjustmentHistoryEntry>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfiguration(new DegreePlanConfiguration());
        modelBuilder.ApplyConfiguration(new PlannedCourseConfiguration());
        modelBuilder.ApplyConfiguration(new AdjustmentHistoryEntryConfiguration());
    }
}
