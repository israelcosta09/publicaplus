using PublicaPlus.SharedKernel.Domain.Attributes;

namespace PublicaPlus.StudyNotebook.Service.Domain.GuidedExercises;

[ValueObject]
public readonly record struct GuidedExerciseId(Guid Value)
{
    public static GuidedExerciseId New() => new(Guid.NewGuid());

    public static GuidedExerciseId From(Guid value)
    {
        if (value == Guid.Empty)
        {
            throw new ArgumentException("Guided exercise identifier cannot be empty.", nameof(value));
        }

        return new GuidedExerciseId(value);
    }

    public static bool TryParse(string? text, out GuidedExerciseId id)
    {
        if (Guid.TryParse(text, out var guid) && guid != Guid.Empty)
        {
            id = new GuidedExerciseId(guid);
            return true;
        }

        id = default;
        return false;
    }

    public override string ToString() => Value.ToString();
}
