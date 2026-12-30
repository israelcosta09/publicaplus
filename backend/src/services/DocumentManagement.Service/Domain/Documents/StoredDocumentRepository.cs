using Microsoft.EntityFrameworkCore;
using PublicaPlus.DocumentManagement.Service.Syntactic.Persistence;
using PublicaPlus.SharedKernel.Domain.Results;

namespace PublicaPlus.DocumentManagement.Service.Domain.Documents;

public sealed class StoredDocumentRepository(DocumentManagementDbContext dbContext)
{
    public async Task<IReadOnlyList<StoredDocument>> ListAsync(
        DocumentCategory? category = null,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.StoredDocuments
            .AsNoTracking()
            .Where(d => d.DisposedAt == null);

        if (category.HasValue)
        {
            var filterCategory = category.Value;
            query = query.Where(d => d.Category == filterCategory);
        }

        return await query
            .OrderByDescending(d => d.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<StoredDocument?> GetByIdAsync(
        DocumentId id,
        CancellationToken cancellationToken = default)
        => await dbContext.StoredDocuments
            .AsNoTracking()
            .FirstOrDefaultAsync(d => d.Id == id && d.DisposedAt == null, cancellationToken);

    public async Task AddAsync(
        StoredDocument document,
        CancellationToken cancellationToken = default)
    {
        await dbContext.StoredDocuments.AddAsync(document, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<Result> MarkDisposedAsync(
        DocumentId id,
        CancellationToken cancellationToken = default)
    {
        var existing = await dbContext.StoredDocuments
            .FirstOrDefaultAsync(d => d.Id == id && d.DisposedAt == null, cancellationToken);

        if (existing is null)
        {
            return Result.NotFound($"Document '{id}' was not found.");
        }

        existing.MarkDisposed();
        await dbContext.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
