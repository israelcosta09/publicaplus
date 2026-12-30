using Microsoft.EntityFrameworkCore;
using PublicaPlus.SharedKernel.Domain.Results;
using PublicaPlus.StudyNotebook.Service.Syntactic.Persistence;

namespace PublicaPlus.StudyNotebook.Service.Domain.GuidedExercises;

public sealed class GuidedExerciseRepository(StudyNotebookDbContext dbContext)
{
    public async Task<IReadOnlyList<GuidedExercise>> ListAsync(
        string? courseCode = null,
        string? concept = null,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.GuidedExercises.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(courseCode))
        {
            var normalizedCode = courseCode.Trim().ToUpperInvariant();
            query = query.Where(e => e.CourseCode == normalizedCode);
        }

        if (!string.IsNullOrWhiteSpace(concept))
        {
            var term = concept.Trim();
            query = query.Where(e => EF.Functions.ILike(e.ConceptTitle, $"%{term}%"));
        }

        return await query
            .OrderByDescending(e => e.UpdatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<GuidedExercise?> GetByIdAsync(
        GuidedExerciseId id,
        CancellationToken cancellationToken = default)
        => await dbContext.GuidedExercises
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.Id == id, cancellationToken);

    public async Task AddAsync(
        GuidedExercise exercise,
        CancellationToken cancellationToken = default)
    {
        await dbContext.GuidedExercises.AddAsync(exercise, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<Result> ApplyDiagnosticAsync(
        GuidedExerciseId id,
        string? studentAnswerText,
        string? ocrImageBase64,
        string diagnosticFeedback,
        string masteryStatus,
        CancellationToken cancellationToken = default)
    {
        var existing = await dbContext.GuidedExercises
            .FirstOrDefaultAsync(e => e.Id == id, cancellationToken);

        if (existing is null)
        {
            return Result.NotFound($"Guided exercise '{id}' was not found.");
        }

        existing.ApplyDiagnostic(
            studentAnswerText,
            ocrImageBase64,
            diagnosticFeedback,
            masteryStatus);

        await dbContext.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    public async Task<Result> DeleteAsync(
        GuidedExerciseId id,
        CancellationToken cancellationToken = default)
    {
        var existing = await dbContext.GuidedExercises
            .FirstOrDefaultAsync(e => e.Id == id, cancellationToken);

        if (existing is null)
        {
            return Result.NotFound($"Guided exercise '{id}' was not found.");
        }

        dbContext.GuidedExercises.Remove(existing);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
