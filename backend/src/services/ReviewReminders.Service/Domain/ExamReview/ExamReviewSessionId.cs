using PublicaPlus.SharedKernel.Domain.Attributes;

namespace PublicaPlus.ReviewReminders.Service.Domain.ExamReview;

[ValueObject]
public readonly record struct ExamReviewSessionId(Guid Value)
{
    public static ExamReviewSessionId New() => new(Guid.NewGuid());

    public static ExamReviewSessionId From(Guid value)
    {
        if (value == Guid.Empty)
        {
            throw new ArgumentException("Exam review session identifier cannot be empty.", nameof(value));
        }

        return new ExamReviewSessionId(value);
    }

    public static bool TryParse(string? text, out ExamReviewSessionId id)
    {
        if (Guid.TryParse(text, out var guid) && guid != Guid.Empty)
        {
            id = new ExamReviewSessionId(guid);
            return true;
        }

        id = default;
        return false;
    }

    public override string ToString() => Value.ToString();
}
