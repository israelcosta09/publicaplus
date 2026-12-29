using System.ComponentModel.DataAnnotations;
using PublicaPlus.ConsolidacaoRevisaoLembretes.Service.Domain.Eventos;
using PublicaPlus.SharedKernel.Domain.Identidade;

namespace PublicaPlus.ConsolidacaoRevisaoLembretes.Service.Domain.Lembretes;

public sealed class Lembrete
{
    public LembreteId Id { get; set; }

    public AlunoId AlunoId { get; set; }

    [Required(ErrorMessage = "O título do lembrete é obrigatório.")]
    [StringLength(200, MinimumLength = 3, ErrorMessage = "O título deve ter entre 3 e 200 caracteres.")]
    public string Titulo { get; set; } = string.Empty;

    [StringLength(1000, ErrorMessage = "A descrição deve ter no máximo 1000 caracteres.")]
    public string Descricao { get; set; } = string.Empty;

    public TipoLembrete Tipo { get; set; } = TipoLembrete.RevisaoEspacada;

    public DateTimeOffset AgendadoPara { get; set; }

    public bool Concluido { get; set; }

    public DateTimeOffset CriadoEm { get; set; }

    public DateTimeOffset? AtualizadoEm { get; set; }

    public List<LembreteCriado> EventosEmitidos { get; } = [];

    public Lembrete()
    {
    }

    public static Lembrete Criar(
        AlunoId alunoId,
        string titulo,
        string descricao,
        TipoLembrete tipo,
        DateTimeOffset agendadoPara)
    {
        if (alunoId.Valor == Guid.Empty)
        {
            throw new ArgumentException("O identificador do aluno é obrigatório.", nameof(alunoId));
        }

        if (string.IsNullOrWhiteSpace(titulo))
        {
            throw new ArgumentException("O título do lembrete é obrigatório.", nameof(titulo));
        }

        var agora = DateTimeOffset.UtcNow;
        var lembrete = new Lembrete
        {
            Id = LembreteId.Novo(),
            AlunoId = alunoId,
            Titulo = titulo.Trim(),
            Descricao = descricao?.Trim() ?? string.Empty,
            Tipo = TipoLembrete.De(tipo.Codigo),
            AgendadoPara = agendadoPara,
            Concluido = false,
            CriadoEm = agora
        };

        lembrete.EventosEmitidos.Add(new LembreteCriado(
            lembrete.Id,
            lembrete.AlunoId,
            lembrete.Titulo,
            lembrete.Tipo,
            lembrete.AgendadoPara,
            agora));

        return lembrete;
    }

    public void Atualizar(
        string titulo,
        string descricao,
        TipoLembrete tipo,
        DateTimeOffset agendadoPara,
        bool concluido)
    {
        if (string.IsNullOrWhiteSpace(titulo))
        {
            throw new ArgumentException("O título do lembrete é obrigatório.", nameof(titulo));
        }

        Titulo = titulo.Trim();
        Descricao = descricao?.Trim() ?? string.Empty;
        Tipo = TipoLembrete.De(tipo.Codigo);
        AgendadoPara = agendadoPara;
        Concluido = concluido;
        AtualizadoEm = DateTimeOffset.UtcNow;
    }
}
