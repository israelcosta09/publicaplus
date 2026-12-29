namespace PublicaPlus.SharedKernel.Domain.Identidade;

public readonly record struct AlunoId(Guid Valor)
{
    public static AlunoId Novo() => new(Guid.NewGuid());

    public static AlunoId De(Guid valor)
    {
        if (valor == Guid.Empty)
        {
            throw new ArgumentException("O identificador do aluno não pode ser vazio.", nameof(valor));
        }

        return new AlunoId(valor);
    }

    public static bool TentarConverter(string? texto, out AlunoId id)
    {
        if (Guid.TryParse(texto, out var guid) && guid != Guid.Empty)
        {
            id = new AlunoId(guid);
            return true;
        }

        id = default;
        return false;
    }

    public override string ToString() => Valor.ToString();
}
