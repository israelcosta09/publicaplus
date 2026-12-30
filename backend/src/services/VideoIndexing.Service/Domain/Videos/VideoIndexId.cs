using PublicaPlus.SharedKernel.Domain.Attributes;

namespace PublicaPlus.VideoIndexing.Service.Domain.Videos;

[ValueObject]
public readonly record struct VideoIndexId(Guid Value)
{
    public static VideoIndexId New() => new(Guid.NewGuid());

    public static VideoIndexId From(Guid value)
    {
        if (value == Guid.Empty)
        {
            throw new ArgumentException("Video index identifier cannot be empty.", nameof(value));
        }

        return new VideoIndexId(value);
    }

    public static bool TryParse(string? text, out VideoIndexId id)
    {
        if (Guid.TryParse(text, out var guid) && guid != Guid.Empty)
        {
            id = new VideoIndexId(guid);
            return true;
        }

        id = default;
        return false;
    }

    public override string ToString() => Value.ToString();
}
