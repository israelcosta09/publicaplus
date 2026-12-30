using Microsoft.EntityFrameworkCore;
using PublicaPlus.ReviewReminders.Service.Syntactic.Persistence;
using PublicaPlus.SharedKernel.Domain.Results;

namespace PublicaPlus.ReviewReminders.Service.Domain.ExamReview;

public sealed class ExamReviewRepository(ReviewRemindersDbContext dbContext)
{
    public async Task<ExamReviewSession?> GetByIdAsync(
        ExamReviewSessionId id,
        CancellationToken cancellationToken = default)
        => await dbContext.ExamReviewSessions
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == id, cancellationToken);

    public async Task<IReadOnlyList<ExamReviewSession>> ListAsync(
        string? courseCode = null,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.ExamReviewSessions.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(courseCode))
        {
            var normalized = courseCode.Trim().ToUpperInvariant();
            query = query.Where(s => s.CourseCode == normalized);
        }

        return await query
            .OrderBy(s => s.TargetExamDate)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(ExamReviewSession session, CancellationToken cancellationToken = default)
    {
        await dbContext.ExamReviewSessions.AddAsync(session, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<Result> CompleteAsync(
        ExamReviewSessionId id,
        CancellationToken cancellationToken = default)
    {
        var existing = await dbContext.ExamReviewSessions
            .FirstOrDefaultAsync(s => s.Id == id, cancellationToken);

        if (existing is null)
        {
            return Result.NotFound($"Exam review session '{id}' was not found.");
        }

        existing.MarkCompleted();
        await dbContext.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    public async Task<Result> DeleteAsync(
        ExamReviewSessionId id,
        CancellationToken cancellationToken = default)
    {
        var existing = await dbContext.ExamReviewSessions
            .FirstOrDefaultAsync(s => s.Id == id, cancellationToken);

        if (existing is null)
        {
            return Result.NotFound($"Exam review session '{id}' was not found.");
        }

        dbContext.ExamReviewSessions.Remove(existing);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
