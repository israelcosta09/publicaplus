using PublicaPlus.SharedKernel.Domain.Attributes;

namespace PublicaPlus.StudyNotebook.Service.Domain.Notebook;

[ValueObject]
public readonly record struct NotebookPageId(Guid Value)
{
    public static NotebookPageId New() => new(Guid.NewGuid());

    public static NotebookPageId From(Guid value)
    {
        if (value == Guid.Empty)
        {
            throw new ArgumentException("Notebook page identifier cannot be empty.", nameof(value));
        }

        return new NotebookPageId(value);
    }

    public static bool TryParse(string? text, out NotebookPageId id)
    {
        if (Guid.TryParse(text, out var guid) && guid != Guid.Empty)
        {
            id = new NotebookPageId(guid);
            return true;
        }

        id = default;
        return false;
    }

    public override string ToString() => Value.ToString();
}
