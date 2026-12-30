using Microsoft.EntityFrameworkCore;
using PublicaPlus.DegreePlanning.Service.Syntactic.Persistence;
using PublicaPlus.SharedKernel.Application.Identity;

namespace PublicaPlus.DegreePlanning.Service.Domain.Planning;

public sealed class DegreePlanRepository(DegreePlanningDbContext dbContext, StudentContext studentContext)
{
    public async Task<DegreePlan?> GetCurrentAsync(CancellationToken cancellationToken = default)
    {
        var query = dbContext.DegreePlans
            .AsNoTracking()
            .Include(plan => plan.Courses)
            .AsQueryable();

        if (studentContext.CurrentStudentId is { } studentId)
        {
            query = query.Where(plan => plan.StudentId == studentId);
        }

        return await query.FirstOrDefaultAsync(cancellationToken);
    }

    public async Task AddAsync(DegreePlan plan, CancellationToken cancellationToken = default)
    {
        await dbContext.DegreePlans.AddAsync(plan, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task ReplaceAsync(DegreePlan plan, CancellationToken cancellationToken = default)
    {
        var existing = await dbContext.DegreePlans
            .Include(p => p.Courses)
            .FirstOrDefaultAsync(p => p.StudentId == plan.StudentId, cancellationToken);

        if (existing is not null)
        {
            dbContext.DegreePlans.Remove(existing);
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        await dbContext.DegreePlans.AddAsync(plan, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
