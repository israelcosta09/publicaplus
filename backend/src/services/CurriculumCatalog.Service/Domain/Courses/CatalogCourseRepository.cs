using Microsoft.EntityFrameworkCore;
using PublicaPlus.CurriculumCatalog.Service.Syntactic.Persistence;

namespace PublicaPlus.CurriculumCatalog.Service.Domain.Courses;

public sealed class CatalogCourseRepository(CurriculumCatalogDbContext dbContext)
{
    public async Task<IReadOnlyList<CatalogCourse>> ListAsync(
        string? search = null,
        string? categoryCode = null,
        int? offeredInQuarter = null,
        CancellationToken cancellationToken = default)
    {
        IQueryable<CatalogCourse> query = dbContext.CatalogCourses.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(categoryCode))
        {
            var category = CourseCategory.From(categoryCode);
            query = query.Where(c => c.Category == category);
        }

        if (offeredInQuarter is 1)
        {
            query = query.Where(c => c.OfferedQ1);
        }
        else if (offeredInQuarter is 2)
        {
            query = query.Where(c => c.OfferedQ2);
        }
        else if (offeredInQuarter is 3)
        {
            query = query.Where(c => c.OfferedQ3);
        }

        var courses = await query
            .OrderBy(c => c.Code)
            .ToListAsync(cancellationToken);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            courses = courses
                .Where(c =>
                    c.Code.Value.Contains(term, StringComparison.OrdinalIgnoreCase)
                    || c.Name.Contains(term, StringComparison.OrdinalIgnoreCase)
                    || (c.Syllabus is not null && c.Syllabus.Contains(term, StringComparison.OrdinalIgnoreCase)))
                .ToList();
        }

        return courses;
    }

    public Task<CatalogCourse?> GetByCodeAsync(CourseCode code, CancellationToken cancellationToken = default)
    {
        return dbContext.CatalogCourses
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Code == code, cancellationToken);
    }
}
