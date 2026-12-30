namespace PublicaPlus.DegreePlanning.Service.Domain.Planning;

public sealed class AcademicCoefficientsCalculator
{
    public const int DefaultBctTarget = 108;
    public const int DefaultAeroTarget = 202;
    public const int DefaultTotalTarget = 310;

    public AcademicCoefficients Calculate(DegreePlan plan)
    {
        var gradedCourses = plan.Courses
            .Where(c => c.Grade.HasValue && (c.Status == CourseStatus.Completed || c.Status == CourseStatus.Failed))
            .ToList();

        var totalGradedCredits = gradedCourses.Sum(c => c.Credits.CpCredits);
        var cr = totalGradedCredits > 0
            ? Math.Round(
                gradedCourses.Sum(c => c.Grade!.Value.ToNumericPoints() * c.Credits.CpCredits) / totalGradedCredits,
                3)
            : 0m;

        var bestAttemptsByCode = gradedCourses
            .GroupBy(c => c.CourseCode.Value, StringComparer.OrdinalIgnoreCase)
            .Select(group => group
                .OrderByDescending(c => c.Grade!.Value.ToNumericPoints())
                .First())
            .ToList();

        var totalBestCredits = bestAttemptsByCode.Sum(c => c.Credits.CpCredits);
        var ca = totalBestCredits > 0
            ? Math.Round(
                bestAttemptsByCode.Sum(c => c.Grade!.Value.ToNumericPoints() * c.Credits.CpCredits) / totalBestCredits,
                3)
            : 0m;

        var completedUnique = plan.Courses
            .Where(c => c.Status == CourseStatus.Completed)
            .GroupBy(c => c.CourseCode.Value, StringComparer.OrdinalIgnoreCase)
            .Select(group => group.First())
            .ToList();

        var bctCredits = completedUnique
            .Where(c => c.CourseCode.Value.StartsWith("BC", StringComparison.OrdinalIgnoreCase))
            .Sum(c => c.Credits.CpCredits);

        var aeroCredits = completedUnique
            .Where(c => !c.CourseCode.Value.StartsWith("BC", StringComparison.OrdinalIgnoreCase))
            .Sum(c => c.Credits.CpCredits);

        var totalCredits = bctCredits + aeroCredits;
        var cp = DefaultTotalTarget > 0
            ? Math.Min(1.0m, Math.Round((decimal)totalCredits / DefaultTotalTarget, 3))
            : 0m;

        return new AcademicCoefficients(
            cr,
            ca,
            cp,
            bctCredits,
            DefaultBctTarget,
            aeroCredits,
            DefaultAeroTarget,
            totalCredits,
            DefaultTotalTarget);
    }
}
