using Microsoft.EntityFrameworkCore;
using PublicaPlus.ActiveValidation.Service.Syntactic.Persistence;
using PublicaPlus.SharedKernel.Domain.Results;

namespace PublicaPlus.ActiveValidation.Service.Domain.Feynman;

public sealed class FeynmanSessionRepository(ActiveValidationDbContext dbContext)
{
    public async Task<IReadOnlyList<FeynmanSession>> ListAsync(
        string? courseCode = null,
        string? concept = null,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.FeynmanSessions.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(courseCode))
        {
            var normalizedCode = courseCode.Trim().ToUpperInvariant();
            query = query.Where(s => s.CourseCode == normalizedCode);
        }

        if (!string.IsNullOrWhiteSpace(concept))
        {
            var term = concept.Trim();
            query = query.Where(s => EF.Functions.ILike(s.ConceptTitle, $"%{term}%"));
        }

        return await query
            .OrderByDescending(s => s.UpdatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<FeynmanSession?> GetByIdAsync(
        FeynmanSessionId id,
        CancellationToken cancellationToken = default)
        => await dbContext.FeynmanSessions
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == id, cancellationToken);

    public async Task AddAsync(
        FeynmanSession session,
        CancellationToken cancellationToken = default)
    {
        await dbContext.FeynmanSessions.AddAsync(session, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<Result> UpdateEvaluationAsync(
        FeynmanSessionId id,
        string studentExplanation,
        int clarityScore,
        MasteryLevel masteryLevel,
        string feedbackSummary,
        string guidingQuestion,
        CancellationToken cancellationToken = default)
    {
        var existing = await dbContext.FeynmanSessions
            .FirstOrDefaultAsync(s => s.Id == id, cancellationToken);

        if (existing is null)
        {
            return Result.NotFound($"Feynman session '{id}' was not found.");
        }

        existing.ApplyEvaluation(
            studentExplanation,
            clarityScore,
            masteryLevel,
            feedbackSummary,
            guidingQuestion);

        await dbContext.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    public async Task<Result> DeleteAsync(
        FeynmanSessionId id,
        CancellationToken cancellationToken = default)
    {
        var existing = await dbContext.FeynmanSessions
            .FirstOrDefaultAsync(s => s.Id == id, cancellationToken);

        if (existing is null)
        {
            return Result.NotFound($"Feynman session '{id}' was not found.");
        }

        dbContext.FeynmanSessions.Remove(existing);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
