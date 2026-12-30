using Microsoft.EntityFrameworkCore;
using PublicaPlus.SharedKernel.Domain.Results;
using PublicaPlus.VideoIndexing.Service.Syntactic.Persistence;

namespace PublicaPlus.VideoIndexing.Service.Domain.Videos;

public sealed class IndexedVideoRepository(VideoIndexingDbContext dbContext)
{
    public async Task<IReadOnlyList<IndexedVideo>> ListAsync(
        string? courseCode = null,
        string? concept = null,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.IndexedVideos.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(courseCode))
        {
            var normalizedCode = courseCode.Trim().ToUpperInvariant();
            query = query.Where(v => v.CourseCode == normalizedCode);
        }

        if (!string.IsNullOrWhiteSpace(concept))
        {
            var term = concept.Trim();
            query = query.Where(v => EF.Functions.ILike(v.ConceptTitle, $"%{term}%"));
        }

        return await query
            .OrderByDescending(v => v.UpdatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<IndexedVideo?> GetByIdAsync(
        VideoIndexId id,
        CancellationToken cancellationToken = default)
        => await dbContext.IndexedVideos
            .AsNoTracking()
            .FirstOrDefaultAsync(v => v.Id == id, cancellationToken);

    public async Task AddAsync(
        IndexedVideo video,
        CancellationToken cancellationToken = default)
    {
        await dbContext.IndexedVideos.AddAsync(video, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<Result> UpdateAsync(
        VideoIndexId id,
        IndexedVideo updated,
        CancellationToken cancellationToken = default)
    {
        var existing = await dbContext.IndexedVideos
            .FirstOrDefaultAsync(v => v.Id == id, cancellationToken);

        if (existing is null)
        {
            return Result.NotFound($"Indexed video '{id}' was not found.");
        }

        existing.UpdateDetails(
            updated.CourseCode,
            updated.ConceptTitle,
            updated.VideoUrl,
            updated.VideoTitle,
            updated.TimestampSeconds,
            updated.Note);

        await dbContext.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    public async Task<Result> DeleteAsync(
        VideoIndexId id,
        CancellationToken cancellationToken = default)
    {
        var existing = await dbContext.IndexedVideos
            .FirstOrDefaultAsync(v => v.Id == id, cancellationToken);

        if (existing is null)
        {
            return Result.NotFound($"Indexed video '{id}' was not found.");
        }

        dbContext.IndexedVideos.Remove(existing);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
