using Microsoft.EntityFrameworkCore;
using PublicaPlus.ReviewReminders.Service.Syntactic.Persistence;
using PublicaPlus.SharedKernel.Domain.Results;

namespace PublicaPlus.ReviewReminders.Service.Domain.MindMap;

public sealed class MindMapRepository(ReviewRemindersDbContext dbContext)
{
    public async Task<MindMapNode?> GetByIdAsync(
        MindMapNodeId id,
        CancellationToken cancellationToken = default)
        => await dbContext.MindMapNodes
            .AsNoTracking()
            .FirstOrDefaultAsync(n => n.Id == id, cancellationToken);

    public async Task<IReadOnlyList<MindMapNode>> ListAsync(
        string? courseCode = null,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.MindMapNodes.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(courseCode))
        {
            var normalized = courseCode.Trim().ToUpperInvariant();
            query = query.Where(n => n.CourseCode == normalized);
        }

        return await query
            .OrderBy(n => n.ConceptTitle)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(MindMapNode node, CancellationToken cancellationToken = default)
    {
        await dbContext.MindMapNodes.AddAsync(node, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<Result> UpdateAsync(
        MindMapNode node,
        CancellationToken cancellationToken = default)
    {
        var existing = await dbContext.MindMapNodes
            .FirstOrDefaultAsync(n => n.Id == node.Id, cancellationToken);

        if (existing is null)
        {
            return Result.NotFound($"Mind map node '{node.Id}' was not found.");
        }

        existing.Update(
            node.CourseCode,
            node.ConceptTitle,
            node.ParentNodeId,
            node.MasteryStatus,
            node.Notes);

        await dbContext.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    public async Task<Result> DeleteAsync(
        MindMapNodeId id,
        CancellationToken cancellationToken = default)
    {
        var existing = await dbContext.MindMapNodes
            .FirstOrDefaultAsync(n => n.Id == id, cancellationToken);

        if (existing is null)
        {
            return Result.NotFound($"Mind map node '{id}' was not found.");
        }

        dbContext.MindMapNodes.Remove(existing);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
