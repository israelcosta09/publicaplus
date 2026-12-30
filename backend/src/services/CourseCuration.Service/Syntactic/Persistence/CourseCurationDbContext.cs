using Microsoft.EntityFrameworkCore;
using PublicaPlus.CourseCuration.Service.Domain.Courses;
using PublicaPlus.CourseCuration.Service.Syntactic.Persistence.Configurations;

namespace PublicaPlus.CourseCuration.Service.Syntactic.Persistence;

public sealed class CourseCurationDbContext(DbContextOptions<CourseCurationDbContext> options) : DbContext(options)
{
    public DbSet<CuratedCourse> CuratedCourses => Set<CuratedCourse>();

    public DbSet<CourseConcept> CourseConcepts => Set<CourseConcept>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfiguration(new CuratedCourseConfiguration());
        modelBuilder.ApplyConfiguration(new CourseConceptConfiguration());
    }
}
