using Microsoft.EntityFrameworkCore;
using PublicaPlus.CourseCuration.Service.Syntactic.Persistence;
using PublicaPlus.SharedKernel.Domain.Results;

namespace PublicaPlus.CourseCuration.Service.Domain.Courses;

public sealed class CuratedCourseRepository(CourseCurationDbContext dbContext)
{
    public async Task<IReadOnlyList<CuratedCourse>> ListAsync(
        CancellationToken cancellationToken = default)
        => await dbContext.CuratedCourses
            .AsNoTracking()
            .Include(c => c.Concepts.OrderBy(concept => concept.OrderIndex))
            .OrderByDescending(c => c.CreatedAt)
            .ToListAsync(cancellationToken);

    public async Task<CuratedCourse?> GetByIdAsync(
        CuratedCourseId id,
        CancellationToken cancellationToken = default)
        => await dbContext.CuratedCourses
            .AsNoTracking()
            .Include(c => c.Concepts.OrderBy(concept => concept.OrderIndex))
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

    public async Task AddAsync(
        CuratedCourse course,
        CancellationToken cancellationToken = default)
    {
        await dbContext.CuratedCourses.AddAsync(course, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<Result> UpdateAsync(
        CuratedCourse course,
        CancellationToken cancellationToken = default)
    {
        var existing = await dbContext.CuratedCourses
            .FirstOrDefaultAsync(c => c.Id == course.Id, cancellationToken);

        if (existing is null)
        {
            return Result.NotFound($"Curated course '{course.Id}' was not found.");
        }

        existing.Update(
            course.CourseCode,
            course.CourseName,
            course.Quarter,
            course.SyllabusSource);

        await dbContext.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    public async Task<Result> DeleteAsync(
        CuratedCourseId id,
        CancellationToken cancellationToken = default)
    {
        var existing = await dbContext.CuratedCourses
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

        if (existing is null)
        {
            return Result.NotFound($"Curated course '{id}' was not found.");
        }

        dbContext.CuratedCourses.Remove(existing);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    public async Task<IReadOnlyList<CourseConcept>> ListConceptsAsync(
        CuratedCourseId courseId,
        CancellationToken cancellationToken = default)
        => await dbContext.CourseConcepts
            .AsNoTracking()
            .Where(c => c.CuratedCourseId == courseId)
            .OrderBy(c => c.OrderIndex)
            .ToListAsync(cancellationToken);

    public async Task<CourseConcept?> GetConceptByIdAsync(
        CuratedCourseId courseId,
        CourseConceptId conceptId,
        CancellationToken cancellationToken = default)
        => await dbContext.CourseConcepts
            .AsNoTracking()
            .FirstOrDefaultAsync(
                c => c.CuratedCourseId == courseId && c.Id == conceptId,
                cancellationToken);

    public async Task<Result> AddConceptAsync(
        CuratedCourseId courseId,
        CourseConcept concept,
        CancellationToken cancellationToken = default)
    {
        var courseExists = await dbContext.CuratedCourses
            .AnyAsync(c => c.Id == courseId, cancellationToken);

        if (!courseExists)
        {
            return Result.NotFound($"Curated course '{courseId}' was not found.");
        }

        await dbContext.CourseConcepts.AddAsync(concept, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    public async Task<Result> UpdateConceptAsync(
        CuratedCourseId courseId,
        CourseConcept concept,
        CancellationToken cancellationToken = default)
    {
        var existing = await dbContext.CourseConcepts
            .FirstOrDefaultAsync(
                c => c.CuratedCourseId == courseId && c.Id == concept.Id,
                cancellationToken);

        if (existing is null)
        {
            return Result.NotFound($"Concept '{concept.Id}' was not found in course '{courseId}'.");
        }

        existing.Update(concept.Title, concept.OrderIndex, concept.Confirmed);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    public async Task<Result> DeleteConceptAsync(
        CuratedCourseId courseId,
        CourseConceptId conceptId,
        CancellationToken cancellationToken = default)
    {
        var existing = await dbContext.CourseConcepts
            .FirstOrDefaultAsync(
                c => c.CuratedCourseId == courseId && c.Id == conceptId,
                cancellationToken);

        if (existing is null)
        {
            return Result.NotFound($"Concept '{conceptId}' was not found in course '{courseId}'.");
        }

        dbContext.CourseConcepts.Remove(existing);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
