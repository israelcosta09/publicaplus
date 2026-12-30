using PublicaPlus.SharedKernel.Domain.Attributes;

namespace PublicaPlus.DegreePlanning.Service.Domain.Planning;

[ValueObject]
public readonly record struct OnboardingMode(string Value)
{
    public static readonly OnboardingMode SigaaPdf = new("SIGAA_PDF");
    public static readonly OnboardingMode Manual = new("MANUAL");

    public static OnboardingMode From(string value)
    {
        var normalized = value?.Trim().ToUpperInvariant() ?? string.Empty;
        return normalized switch
        {
            "SIGAA_PDF" => SigaaPdf,
            "MANUAL" => Manual,
            _ => throw new ArgumentException(
                $"Invalid onboarding mode '{value}'. Allowed values: SIGAA_PDF, MANUAL.",
                nameof(value))
        };
    }

    public override string ToString() => Value;
}
