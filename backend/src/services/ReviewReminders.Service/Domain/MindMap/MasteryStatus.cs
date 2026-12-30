using PublicaPlus.SharedKernel.Domain.Attributes;

namespace PublicaPlus.ReviewReminders.Service.Domain.MindMap;

[ValueObject]
public readonly record struct MasteryStatus(string Code)
{
    public static readonly MasteryStatus Solid = new("SOLID");
    public static readonly MasteryStatus InProgress = new("IN_PROGRESS");
    public static readonly MasteryStatus Gap = new("GAP");

    public static readonly HashSet<string> AllowedCodes = new(StringComparer.OrdinalIgnoreCase)
    {
        Solid.Code,
        InProgress.Code,
        Gap.Code
    };

    public static MasteryStatus From(string code)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            throw new ArgumentException("Mastery status is required.", nameof(code));
        }

        var normalized = code.Trim().ToUpperInvariant();
        if (!AllowedCodes.Contains(normalized))
        {
            throw new ArgumentException($"Invalid mastery status: '{code}'.", nameof(code));
        }

        return new MasteryStatus(normalized);
    }

    public override string ToString() => Code;
}
