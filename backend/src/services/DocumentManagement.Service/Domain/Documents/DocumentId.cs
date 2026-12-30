using PublicaPlus.SharedKernel.Domain.Attributes;

namespace PublicaPlus.DocumentManagement.Service.Domain.Documents;

[ValueObject]
public readonly record struct DocumentId(Guid Value)
{
    public static DocumentId New() => new(Guid.NewGuid());

    public static DocumentId From(Guid value)
    {
        if (value == Guid.Empty)
        {
            throw new ArgumentException("Document identifier cannot be empty.", nameof(value));
        }

        return new DocumentId(value);
    }

    public static bool TryParse(string? text, out DocumentId id)
    {
        if (Guid.TryParse(text, out var guid) && guid != Guid.Empty)
        {
            id = new DocumentId(guid);
            return true;
        }

        id = default;
        return false;
    }

    public override string ToString() => Value.ToString();
}
