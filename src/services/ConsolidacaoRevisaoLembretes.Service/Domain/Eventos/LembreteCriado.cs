using PublicaPlus.ConsolidacaoRevisaoLembretes.Service.Domain.Lembretes;
using PublicaPlus.SharedKernel.Domain.Identidade;

namespace PublicaPlus.ConsolidacaoRevisaoLembretes.Service.Domain.Eventos;

public sealed record LembreteCriado(
    LembreteId LembreteId,
    AlunoId AlunoId,
    string Titulo,
    TipoLembrete Tipo,
    DateTimeOffset AgendadoPara,
    DateTimeOffset OcorridoEm);
