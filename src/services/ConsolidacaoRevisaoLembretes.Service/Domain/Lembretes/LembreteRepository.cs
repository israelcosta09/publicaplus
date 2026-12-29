using Microsoft.EntityFrameworkCore;
using PublicaPlus.ConsolidacaoRevisaoLembretes.Service.Syntactic.Persistencia;

namespace PublicaPlus.ConsolidacaoRevisaoLembretes.Service.Domain.Lembretes;

public sealed class LembreteRepository(ConsolidacaoDbContext dbContext)
{
    public async Task<Lembrete?> ObterPorIdAsync(LembreteId id, CancellationToken cancellationToken = default)
        => await dbContext.Lembretes
            .AsNoTracking()
            .FirstOrDefaultAsync(l => l.Id == id, cancellationToken);

    public async Task AdicionarAsync(Lembrete lembrete, CancellationToken cancellationToken = default)
    {
        await dbContext.Lembretes.AddAsync(lembrete, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> AtualizarAsync(Lembrete lembrete, CancellationToken cancellationToken = default)
    {
        var existente = await dbContext.Lembretes
            .FirstOrDefaultAsync(l => l.Id == lembrete.Id, cancellationToken);

        if (existente is null)
        {
            return false;
        }

        existente.Atualizar(
            lembrete.Titulo,
            lembrete.Descricao,
            lembrete.Tipo,
            lembrete.AgendadoPara,
            lembrete.Concluido);

        await dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }
}
