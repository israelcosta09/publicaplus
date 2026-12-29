namespace PublicaPlus.ConsolidacaoRevisaoLembretes.Service.Domain.Lembretes;

public readonly record struct TipoLembrete(string Codigo)
{
    public static readonly TipoLembrete RevisaoEspacada = new("REVISAO_ESPACADA");
    public static readonly TipoLembrete Simulado = new("SIMULADO");
    public static readonly TipoLembrete Leitura = new("LEITURA");

    public static readonly HashSet<string> CodigosPermitidos = new(StringComparer.OrdinalIgnoreCase)
    {
        RevisaoEspacada.Codigo,
        Simulado.Codigo,
        Leitura.Codigo
    };

    public static TipoLembrete De(string codigo)
    {
        if (string.IsNullOrWhiteSpace(codigo))
        {
            throw new ArgumentException("O tipo de lembrete é obrigatório.", nameof(codigo));
        }

        var normalizado = codigo.Trim().ToUpperInvariant();
        if (!CodigosPermitidos.Contains(normalizado))
        {
            throw new ArgumentException($"Tipo de lembrete inválido: '{codigo}'.", nameof(codigo));
        }

        return new TipoLembrete(normalizado);
    }

    public override string ToString() => Codigo;
}
