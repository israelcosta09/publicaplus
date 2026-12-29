namespace PublicaPlus.SharedKernel.Semantic.BlobStorage.Models;

public readonly record struct ReferenciaArquivo(
    string Chave,
    string NomeOriginal,
    string TipoConteudo,
    long TamanhoBytes)
{
    public static ReferenciaArquivo Criar(
        string chave,
        string nomeOriginal,
        string tipoConteudo,
        long tamanhoBytes)
    {
        if (string.IsNullOrWhiteSpace(chave))
        {
            throw new ArgumentException("A chave do arquivo é obrigatória.", nameof(chave));
        }

        if (string.IsNullOrWhiteSpace(nomeOriginal))
        {
            throw new ArgumentException("O nome original do arquivo é obrigatório.", nameof(nomeOriginal));
        }

        if (tamanhoBytes < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(tamanhoBytes), "O tamanho do arquivo não pode ser negativo.");
        }

        return new ReferenciaArquivo(
            chave.Trim(),
            nomeOriginal.Trim(),
            string.IsNullOrWhiteSpace(tipoConteudo) ? "application/octet-stream" : tipoConteudo.Trim(),
            tamanhoBytes);
    }
}
