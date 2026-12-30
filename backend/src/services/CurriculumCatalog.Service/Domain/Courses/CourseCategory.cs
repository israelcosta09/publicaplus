using PublicaPlus.SharedKernel.Domain.Attributes;

namespace PublicaPlus.CurriculumCatalog.Service.Domain.Courses;

[ValueObject]
public readonly record struct CourseCategory(string Code)
{
    public static readonly CourseCategory MandatoryBct = new("MANDATORY_BCT");
    public static readonly CourseCategory MandatoryAero = new("MANDATORY_AERO");
    public static readonly CourseCategory CommonEngineering = new("COMMON_ENGINEERING");
    public static readonly CourseCategory LimitedOption = new("LIMITED_OPTION");
    public static readonly CourseCategory FreeOption = new("FREE_OPTION");
    public static readonly CourseCategory IntegratingComponent = new("INTEGRATING_COMPONENT");

    public static readonly HashSet<string> AllowedCodes = new(StringComparer.OrdinalIgnoreCase)
    {
        MandatoryBct.Code,
        MandatoryAero.Code,
        CommonEngineering.Code,
        LimitedOption.Code,
        FreeOption.Code,
        IntegratingComponent.Code
    };

    public static CourseCategory From(string code)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            throw new ArgumentException("Course category is required.", nameof(code));
        }

        var normalized = code.Trim().ToUpperInvariant();
        if (!AllowedCodes.Contains(normalized))
        {
            throw new ArgumentException($"Invalid course category: '{code}'.", nameof(code));
        }

        return new CourseCategory(normalized);
    }

    public override string ToString() => Code;
}
