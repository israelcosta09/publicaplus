using Microsoft.EntityFrameworkCore;
using PublicaPlus.SharedKernel.Domain.Results;
using PublicaPlus.StudyNotebook.Service.Syntactic.Persistence;

namespace PublicaPlus.StudyNotebook.Service.Domain.Notebook;

public sealed class NotebookPageRepository(StudyNotebookDbContext dbContext)
{
    public async Task<IReadOnlyList<NotebookPage>> ListByCourseAsync(
        string? courseCode = null,
        string? concept = null,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.NotebookPages.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(courseCode))
        {
            var normalizedCode = courseCode.Trim().ToUpperInvariant();
            query = query.Where(p => p.CourseCode == normalizedCode);
        }

        if (!string.IsNullOrWhiteSpace(concept))
        {
            var term = concept.Trim();
            query = query.Where(p => EF.Functions.ILike(p.ConceptTitle, $"%{term}%"));
        }

        return await query
            .OrderBy(p => p.OrderIndex)
            .ThenBy(p => p.ConceptTitle)
            .ToListAsync(cancellationToken);
    }

    public async Task<NotebookPage?> GetByIdAsync(
        NotebookPageId id,
        CancellationToken cancellationToken = default)
        => await dbContext.NotebookPages
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

    public async Task AddAsync(
        NotebookPage page,
        CancellationToken cancellationToken = default)
    {
        await dbContext.NotebookPages.AddAsync(page, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<Result> UpdateAsync(
        NotebookPage page,
        CancellationToken cancellationToken = default)
    {
        var existing = await dbContext.NotebookPages
            .FirstOrDefaultAsync(p => p.Id == page.Id, cancellationToken);

        if (existing is null)
        {
            return Result.NotFound($"Notebook page '{page.Id}' was not found.");
        }

        existing.UpdateContent(
            page.CourseCode,
            page.ConceptTitle,
            page.SceneJson,
            page.LatexBlocksJson,
            page.VideoUrl,
            page.VideoTimestampSeconds);

        await dbContext.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    public async Task<Result> DeleteAsync(
        NotebookPageId id,
        CancellationToken cancellationToken = default)
    {
        var existing = await dbContext.NotebookPages
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

        if (existing is null)
        {
            return Result.NotFound($"Notebook page '{id}' was not found.");
        }

        dbContext.NotebookPages.Remove(existing);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
