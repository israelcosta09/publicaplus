using Microsoft.EntityFrameworkCore;
using PublicaPlus.ConsolidacaoRevisaoLembretes.Service.Domain.Lembretes;
using PublicaPlus.ConsolidacaoRevisaoLembretes.Service.Syntactic.Persistencia;
using PublicaPlus.SharedKernel.Domain.Identidade;
using Testcontainers.PostgreSql;
using Xunit;

namespace PublicaPlus.ConsolidacaoRevisaoLembretes.Tests.Integracao;

public sealed class LembreteRepositoryTests
{
    [Fact]
    public async Task AdicionarEObterPorId_DevePersistirERecuperarLembreteNoPostgreSql()
    {
        await using var container = new PostgreSqlBuilder()
            .WithImage("postgres:17-alpine")
            .WithDatabase("consolidacao_test")
            .WithUsername("postgres")
            .WithPassword("postgres")
            .Build();

        await container.StartAsync();

        var opcoes = new DbContextOptionsBuilder<ConsolidacaoDbContext>()
            .UseNpgsql(container.GetConnectionString())
            .Options;

        await using var dbContext = new ConsolidacaoDbContext(opcoes);
        await dbContext.Database.EnsureCreatedAsync();

        var repositorio = new LembreteRepository(dbContext);
        var lembrete = Lembrete.Criar(
            AlunoId.Novo(),
            "Simulado de Português",
            "Resolver 30 questões da banca Cebraspe.",
            TipoLembrete.Simulado,
            DateTimeOffset.UtcNow.AddDays(1));

        await repositorio.AdicionarAsync(lembrete);

        var recuperado = await repositorio.ObterPorIdAsync(lembrete.Id);

        Assert.NotNull(recuperado);
        Assert.Equal(lembrete.Id, recuperado.Id);
        Assert.Equal(lembrete.Titulo, recuperado.Titulo);
        Assert.Equal(TipoLembrete.Simulado, recuperado.Tipo);
    }
}
