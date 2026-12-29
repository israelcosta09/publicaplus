using PublicaPlus.ConsolidacaoRevisaoLembretes.Service.Domain.Lembretes;
using PublicaPlus.SharedKernel.Domain.Identidade;
using Xunit;

namespace PublicaPlus.ConsolidacaoRevisaoLembretes.Tests.Unitarios;

public sealed class LembreteTests
{
    [Fact]
    public void Criar_DeveGerarLembreteValidoEEmitirEventoLembreteCriado()
    {
        var alunoId = AlunoId.Novo();
        var agendadoPara = DateTimeOffset.UtcNow.AddDays(2);

        var lembrete = Lembrete.Criar(
            alunoId,
            "Revisar Direito Administrativo",
            "Atos administrativos e poderes da Administração.",
            TipoLembrete.RevisaoEspacada,
            agendadoPara);

        Assert.NotEqual(Guid.Empty, lembrete.Id.Valor);
        Assert.Equal(alunoId, lembrete.AlunoId);
        Assert.Equal("Revisar Direito Administrativo", lembrete.Titulo);
        Assert.Equal(TipoLembrete.RevisaoEspacada, lembrete.Tipo);
        Assert.False(lembrete.Concluido);
        Assert.Single(lembrete.EventosEmitidos);
        Assert.Equal(lembrete.Id, lembrete.EventosEmitidos[0].LembreteId);
    }
}
