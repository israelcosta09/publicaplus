using PublicaPlus.DegreePlanning.Service.Domain.Planning;
using PublicaPlus.SharedKernel.Domain.Identity;
using Xunit;

namespace PublicaPlus.DegreePlanning.Tests.Unit;

public sealed class ChainReallocationServiceTests
{
    private readonly ChainReallocationService _service = new();

    private static DegreePlan CreatePlan(string currentQuarter = "2026.1")
    {
        return new DegreePlan(
            DegreePlanId.New(),
            StudentId.New(),
            InterdisciplinaryDegree.Bct,
            "Ciencia da Computacao",
            AcademicQuarter.From(currentQuarter),
            OnboardingMode.Manual,
            DateTimeOffset.UtcNow,
            null,
            []);
    }

    [Fact]
    public void ApplyIfNeeded_WhenCourseIsCompleted_ReturnsNullAndDoesNotModifyPlan()
    {
        var plan = CreatePlan("2026.1");
        plan.AddCourse(
            CourseCode.From("BCN0404-15"),
            "Funcoes de Varias Variaveis",
            AcademicQuarter.From("2026.1"),
            CourseStatus.Completed,
            CourseGrade.From("A"),
            CreditsTpei.From(4, 0, 0, 4));
        var course = plan.Courses[^1];

        var entry = _service.ApplyIfNeeded(plan, course, CourseStatus.Planned, null);

        Assert.Null(entry);
        Assert.Single(plan.Courses);
    }

    [Fact]
    public void ApplyIfNeeded_WhenCourseCancelled_SchedulesRetakeInNextQuarter()
    {
        var plan = CreatePlan("2026.1");
        plan.AddCourse(
            CourseCode.From("BCN0404-15"),
            "Funcoes de Varias Variaveis",
            AcademicQuarter.From("2026.1"),
            CourseStatus.Cancelled,
            null,
            CreditsTpei.From(4, 0, 0, 4));
        var course = plan.Courses[^1];

        var entry = _service.ApplyIfNeeded(plan, course, CourseStatus.Planned, null);

        Assert.NotNull(entry);
        Assert.Equal("REALLOCATION", entry!.ActionType);
        Assert.Equal(CourseStatus.Cancelled.Value, entry.ReasonStatus);
        Assert.Equal("2026.1", entry.OriginQuarter.Value);
        Assert.Equal("2026.2", entry.TargetQuarter.Value);
        Assert.Contains("BCN0404-15 realocada de 2026.1 para 2026.2", entry.ChainDetails);

        var retake = Assert.Single(plan.Courses, c => c.Status == CourseStatus.Planned);
        Assert.Equal("BCN0404-15", retake.CourseCode.Value);
        Assert.Equal("2026.2", retake.Quarter.Value);
    }

    [Fact]
    public void ApplyIfNeeded_WhenRetakeCausesOverflowAbove24Credits_CascadesAcrossMultipleQuarters()
    {
        var plan = CreatePlan("2026.1");
        plan.AddCourse(
            CourseCode.From("BCN0404-15"),
            "Calculo Numerico",
            AcademicQuarter.From("2026.1"),
            CourseStatus.Failed,
            CourseGrade.From("F"),
            CreditsTpei.From(4, 0, 0, 4));
        var failedCourse = plan.Courses[^1];

        // 2026.2 already has 24 CP credits (4 courses x 6 credits)
        for (var i = 1; i <= 4; i++)
        {
            plan.AddCourse(
                CourseCode.From($"BCM050{i}-15"),
                $"Quarter 2 Course {i}",
                AcademicQuarter.From("2026.2"),
                CourseStatus.Planned,
                null,
                CreditsTpei.From(6, 0, 0, 4));
        }

        // 2026.3 also has 24 CP credits (4 courses x 6 credits) so shifting BCM0504-15 overflows 2026.3 too
        for (var i = 1; i <= 4; i++)
        {
            plan.AddCourse(
                CourseCode.From($"BCS000{i}-15"),
                $"Quarter 3 Course {i}",
                AcademicQuarter.From("2026.3"),
                CourseStatus.Planned,
                null,
                CreditsTpei.From(6, 0, 0, 4));
        }

        var entry = _service.ApplyIfNeeded(plan, failedCourse, CourseStatus.Planned, null);

        Assert.NotNull(entry);
        Assert.Contains("BCN0404-15 realocada de 2026.1 para 2026.2", entry!.ChainDetails);
        Assert.Contains("BCM0504-15 deslocada em cadeia de 2026.2 para 2026.3", entry.ChainDetails);
        Assert.Contains("BCS0004-15 deslocada em cadeia de 2026.3 para 2027.1", entry.ChainDetails);

        var q2Credits = plan.Courses
            .Where(c => c.Status == CourseStatus.Planned && c.Quarter == AcademicQuarter.From("2026.2"))
            .Sum(c => c.Credits.CpCredits);
        var q3Credits = plan.Courses
            .Where(c => c.Status == CourseStatus.Planned && c.Quarter == AcademicQuarter.From("2026.3"))
            .Sum(c => c.Credits.CpCredits);
        var q4Courses = plan.Courses
            .Where(c => c.Status == CourseStatus.Planned && c.Quarter == AcademicQuarter.From("2027.1"))
            .ToList();

        Assert.True(q2Credits <= ChainReallocationService.MaxCreditsPerQuarter);
        Assert.True(q3Credits <= ChainReallocationService.MaxCreditsPerQuarter);
        Assert.Single(q4Courses);
        Assert.Equal("BCS0004-15", q4Courses[0].CourseCode.Value);
    }

    [Fact]
    public void Revert_RestoresPreviousCourseStateAndUndoesCascadeOverflow()
    {
        var plan = CreatePlan("2026.1");
        plan.AddCourse(
            CourseCode.From("BCN0404-15"),
            "Calculo Numerico",
            AcademicQuarter.From("2026.1"),
            CourseStatus.Failed,
            CourseGrade.From("F"),
            CreditsTpei.From(4, 0, 0, 4));
        var course = plan.Courses[^1];

        for (var i = 1; i <= 4; i++)
        {
            plan.AddCourse(
                CourseCode.From($"BCM050{i}-15"),
                $"Quarter 2 Course {i}",
                AcademicQuarter.From("2026.2"),
                CourseStatus.Planned,
                null,
                CreditsTpei.From(6, 0, 0, 4));
        }

        var reallocationEntry = _service.ApplyIfNeeded(
            plan,
            course,
            CourseStatus.Planned,
            null);

        Assert.NotNull(reallocationEntry);
        Assert.Equal(6, plan.Courses.Count);
        Assert.Contains(plan.Courses, c => c.CourseCode.Value == "BCM0504-15" && c.Quarter.Value == "2026.3");

        var reversionEntry = _service.Revert(plan, reallocationEntry!);

        Assert.Equal("REVERSION", reversionEntry.ActionType);
        Assert.Equal(reallocationEntry!.TargetQuarter, reversionEntry.OriginQuarter);
        Assert.Equal(reallocationEntry.OriginQuarter, reversionEntry.TargetQuarter);
        Assert.Equal(5, plan.Courses.Count);

        var restoredOriginal = Assert.Single(plan.Courses, c => c.CourseCode.Value == "BCN0404-15");
        Assert.Equal(CourseStatus.Planned, restoredOriginal.Status);
        Assert.Null(restoredOriginal.Grade);
        Assert.Equal("2026.1", restoredOriginal.Quarter.Value);

        var restoredShifted = Assert.Single(plan.Courses, c => c.CourseCode.Value == "BCM0504-15");
        Assert.Equal("2026.2", restoredShifted.Quarter.Value);
    }
}
