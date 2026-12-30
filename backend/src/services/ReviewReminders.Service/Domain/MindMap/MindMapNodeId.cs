using PublicaPlus.SharedKernel.Domain.Attributes;

namespace PublicaPlus.ReviewReminders.Service.Domain.MindMap;

[ValueObject]
public readonly record struct MindMapNodeId(Guid Value)
{
    public static MindMapNodeId New() => new(Guid.NewGuid());

    public static MindMapNodeId From(Guid value)
    {
        if (value == Guid.Empty)
        {
            throw new ArgumentException("Mind map node identifier cannot be empty.", nameof(value));
        }

        return new MindMapNodeId(value);
    }

    public static bool TryParse(string? text, out MindMapNodeId id)
    {
        if (Guid.TryParse(text, out var guid) && guid != Guid.Empty)
        {
            id = new MindMapNodeId(guid);
            return true;
        }

        id = default;
        return false;
    }

    public override string ToString() => Value.ToString();
}
