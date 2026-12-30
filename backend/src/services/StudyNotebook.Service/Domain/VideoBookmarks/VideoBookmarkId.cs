using PublicaPlus.SharedKernel.Domain.Attributes;

namespace PublicaPlus.StudyNotebook.Service.Domain.VideoBookmarks;

[ValueObject]
public readonly record struct VideoBookmarkId(Guid Value)
{
    public static VideoBookmarkId New() => new(Guid.NewGuid());

    public static VideoBookmarkId From(Guid value)
    {
        if (value == Guid.Empty)
        {
            throw new ArgumentException("Video bookmark identifier cannot be empty.", nameof(value));
        }

        return new VideoBookmarkId(value);
    }

    public static bool TryParse(string? text, out VideoBookmarkId id)
    {
        if (Guid.TryParse(text, out var guid) && guid != Guid.Empty)
        {
            id = new VideoBookmarkId(guid);
            return true;
        }

        id = default;
        return false;
    }

    public override string ToString() => Value.ToString();
}
