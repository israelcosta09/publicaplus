using PublicaPlus.SharedKernel.Domain.Attributes;

namespace PublicaPlus.ActiveValidation.Service.Domain.Feynman;

[ValueObject]
public readonly record struct MasteryLevel(string Value)
{
    public static readonly MasteryLevel NeedsReview = new("NEEDS_REVIEW");
    public static readonly MasteryLevel Developing = new("DEVELOPING");
    public static readonly MasteryLevel Mastered = new("MASTERED");

    public static MasteryLevel From(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return NeedsReview;
        }

        var normalized = value.Trim().ToUpperInvariant();
        return normalized switch
        {
            "NEEDS_REVIEW" => NeedsReview,
            "DEVELOPING" => Developing,
            "MASTERED" => Mastered,
            _ => throw new ArgumentException(
                $"Invalid mastery level '{value}'. Expected NEEDS_REVIEW, DEVELOPING, or MASTERED.",
                nameof(value))
        };
    }

    public static MasteryLevel FromClarityScore(int clarityScore) =>
        clarityScore switch
        {
            >= 80 => Mastered,
            >= 50 => Developing,
            _ => NeedsReview
        };

    public override string ToString() => Value;
}
