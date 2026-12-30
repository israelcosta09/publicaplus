using Microsoft.EntityFrameworkCore;
using PublicaPlus.CurriculumCatalog.Service.Domain.Courses;

namespace PublicaPlus.CurriculumCatalog.Service.Syntactic.Persistence;

public sealed class CurriculumCatalogDbContext(DbContextOptions<CurriculumCatalogDbContext> options)
    : DbContext(options)
{
    public DbSet<CatalogCourse> CatalogCourses => Set<CatalogCourse>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfiguration(new CatalogCourseConfiguration());
    }
}
