using Microsoft.EntityFrameworkCore;
using PublicaPlus.SharedKernel.Domain.Results;
using PublicaPlus.StudyNotebook.Service.Domain.Notebook;
using PublicaPlus.StudyNotebook.Service.Syntactic.Persistence;

namespace PublicaPlus.StudyNotebook.Service.Domain.VideoBookmarks;

public sealed class VideoBookmarkRepository(StudyNotebookDbContext dbContext)
{
    public async Task<IReadOnlyList<VideoBookmark>> ListAsync(
        NotebookPageId? notebookPageId = null,
        string? courseCode = null,
        string? videoUrl = null,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.VideoBookmarks.AsNoTracking();

        if (notebookPageId.HasValue)
        {
            query = query.Where(b => b.NotebookPageId == notebookPageId.Value);
        }

        if (!string.IsNullOrWhiteSpace(courseCode))
        {
            var normalizedCode = courseCode.Trim().ToUpperInvariant();
            query = query.Where(b => b.CourseCode == normalizedCode);
        }

        if (!string.IsNullOrWhiteSpace(videoUrl))
        {
            var normalizedUrl = videoUrl.Trim();
            query = query.Where(b => b.VideoUrl == normalizedUrl);
        }

        return await query
            .OrderBy(b => b.TimestampSeconds)
            .ThenByDescending(b => b.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<VideoBookmark?> GetByIdAsync(
        VideoBookmarkId id,
        CancellationToken cancellationToken = default)
        => await dbContext.VideoBookmarks
            .AsNoTracking()
            .FirstOrDefaultAsync(b => b.Id == id, cancellationToken);

    public async Task AddAsync(
        VideoBookmark bookmark,
        CancellationToken cancellationToken = default)
    {
        await dbContext.VideoBookmarks.AddAsync(bookmark, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<Result> UpdateAsync(
        VideoBookmark bookmark,
        CancellationToken cancellationToken = default)
    {
        var existing = await dbContext.VideoBookmarks
            .FirstOrDefaultAsync(b => b.Id == bookmark.Id, cancellationToken);

        if (existing is null)
        {
            return Result.NotFound($"Video bookmark '{bookmark.Id}' was not found.");
        }

        existing.UpdateDetails(
            bookmark.NotebookPageId,
            bookmark.CourseCode,
            bookmark.VideoUrl,
            bookmark.Title,
            bookmark.TimestampSeconds,
            bookmark.ConceptNote);

        await dbContext.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    public async Task<Result> DeleteAsync(
        VideoBookmarkId id,
        CancellationToken cancellationToken = default)
    {
        var existing = await dbContext.VideoBookmarks
            .FirstOrDefaultAsync(b => b.Id == id, cancellationToken);

        if (existing is null)
        {
            return Result.NotFound($"Video bookmark '{id}' was not found.");
        }

        dbContext.VideoBookmarks.Remove(existing);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
