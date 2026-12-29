using Microsoft.EntityFrameworkCore;
using PublicaPlus.ConsolidacaoRevisaoLembretes.Service.Domain.Lembretes;
using PublicaPlus.ConsolidacaoRevisaoLembretes.Service.Syntactic.Persistencia.Configurations;

namespace PublicaPlus.ConsolidacaoRevisaoLembretes.Service.Syntactic.Persistencia;

public sealed class ConsolidacaoDbContext(DbContextOptions<ConsolidacaoDbContext> options) : DbContext(options)
{
    public DbSet<Lembrete> Lembretes => Set<Lembrete>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfiguration(new LembreteConfiguration());
    }
}
