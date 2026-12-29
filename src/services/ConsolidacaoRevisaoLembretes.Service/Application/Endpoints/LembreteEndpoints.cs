using PublicaPlus.ConsolidacaoRevisaoLembretes.Service.Domain.Lembretes;
using PublicaPlus.SharedKernel.Application.Formatters;
using PublicaPlus.SharedKernel.Domain.Identidade;

namespace PublicaPlus.ConsolidacaoRevisaoLembretes.Service.Application.Endpoints;

public static class LembreteEndpoints
{
    public static RouteGroupBuilder MapearEndpointsLembretes(this IEndpointRouteBuilder app)
    {
        var grupo = app.MapGroup("/lembretes")
            .WithTags("Lembretes");

        grupo.MapPost("/", CriarLembreteAsync)
            .WithName("CriarLembrete")
            .WithSummary("Cria um novo lembrete de revisão ou estudo")
            .Produces<Lembrete>(StatusCodes.Status201Created)
            .ProducesValidationProblem();

        grupo.MapPut("/{id:guid}", AtualizarLembreteAsync)
            .WithName("AtualizarLembrete")
            .WithSummary("Atualiza um lembrete existente pelo identificador na rota")
            .Produces<Lembrete>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound)
            .ProducesValidationProblem();

        grupo.MapGet("/{id:guid}", ObterLembretePorIdAsync)
            .WithName("ObterLembretePorId")
            .WithSummary("Obtém um lembrete pelo identificador")
            .Produces<Lembrete>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound);

        return grupo;
    }

    public static async Task<IResult> CriarLembreteAsync(
        HttpRequest requisicao,
        LembreteRepository repositorio,
        CancellationToken cancellationToken)
    {
        var (entrada, erros) = await EntidadeInputFormatter.LerEValidarAsync<Lembrete>(requisicao, cancellationToken);
        if (entrada is null)
        {
            return Results.ValidationProblem(erros);
        }

        var alunoId = entrada.AlunoId.Valor == Guid.Empty ? AlunoId.Novo() : entrada.AlunoId;
        var lembrete = Lembrete.Criar(
            alunoId,
            entrada.Titulo,
            entrada.Descricao,
            entrada.Tipo,
            entrada.AgendadoPara);

        await repositorio.AdicionarAsync(lembrete, cancellationToken);

        return EntidadeOutputFormatter.SerializarCriado($"/lembretes/{lembrete.Id}", lembrete);
    }

    public static async Task<IResult> AtualizarLembreteAsync(
        Guid id,
        HttpRequest requisicao,
        LembreteRepository repositorio,
        CancellationToken cancellationToken)
    {
        var (entrada, erros) = await EntidadeInputFormatter.LerEValidarAsync<Lembrete>(requisicao, cancellationToken);
        if (entrada is null)
        {
            return Results.ValidationProblem(erros);
        }

        entrada.Id = LembreteId.De(id);
        var atualizado = await repositorio.AtualizarAsync(entrada, cancellationToken);
        if (!atualizado)
        {
            return Results.NotFound();
        }

        var lembreteAtualizado = await repositorio.ObterPorIdAsync(entrada.Id, cancellationToken);
        return EntidadeOutputFormatter.SerializarOk(lembreteAtualizado!);
    }

    public static async Task<IResult> ObterLembretePorIdAsync(
        Guid id,
        LembreteRepository repositorio,
        CancellationToken cancellationToken)
    {
        var lembrete = await repositorio.ObterPorIdAsync(LembreteId.De(id), cancellationToken);
        return lembrete is null
            ? Results.NotFound()
            : EntidadeOutputFormatter.SerializarOk(lembrete);
    }
}
