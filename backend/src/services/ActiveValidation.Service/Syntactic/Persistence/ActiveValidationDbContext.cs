using Microsoft.EntityFrameworkCore;
using PublicaPlus.ActiveValidation.Service.Domain.Feynman;
using PublicaPlus.ActiveValidation.Service.Syntactic.Persistence.Configurations;

namespace PublicaPlus.ActiveValidation.Service.Syntactic.Persistence;

public sealed class ActiveValidationDbContext(DbContextOptions<ActiveValidationDbContext> options) : DbContext(options)
{
    public DbSet<FeynmanSession> FeynmanSessions => Set<FeynmanSession>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfiguration(new FeynmanSessionConfiguration());
    }
}
