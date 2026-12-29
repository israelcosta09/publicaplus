namespace PublicaPlus.ConsolidacaoRevisaoLembretes.Service.Domain.Lembretes;

public readonly record struct LembreteId(Guid Valor)
{
    public static LembreteId Novo() => new(Guid.NewGuid());

    public static LembreteId De(Guid valor)
    {
        if (valor == Guid.Empty)
        {
            throw new ArgumentException("O identificador do lembrete não pode ser vazio.", nameof(valor));
        }

        return new LembreteId(valor);
    }

    public static bool TentarConverter(string? texto, out LembreteId id)
    {
        if (Guid.TryParse(texto, out var guid) && guid != Guid.Empty)
        {
            id = new LembreteId(guid);
            return true;
        }

        id = default;
        return false;
    }

    public override string ToString() => Valor.ToString();
}
