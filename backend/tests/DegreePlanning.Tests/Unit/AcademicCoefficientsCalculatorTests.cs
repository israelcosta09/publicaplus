using PublicaPlus.DegreePlanning.Service.Domain.Planning;
using PublicaPlus.SharedKernel.Domain.Identity;
using Xunit;

namespace PublicaPlus.DegreePlanning.Tests.Unit;

public sealed class AcademicCoefficientsCalculatorTests
{
    private readonly AcademicCoefficientsCalculator _calculator = new();

    private static DegreePlan CreatePlan() => new(
        DegreePlanId.New(),
        StudentId.New(),
        InterdisciplinaryDegree.Bct,
        "Engenharia Aeroespacial",
        AcademicQuarter.From("2026.2"),
        OnboardingMode.Manual,
        DateTimeOffset.UtcNow,
        null,
        []);

    [Fact]
    public void Calculate_EmptyPlan_ReturnsZeroCoefficientsAndDefaultTargets()
    {
        var plan = CreatePlan();

        var result = _calculator.Calculate(plan);

        Assert.Equal(0m, result.Cr);
        Assert.Equal(0m, result.Ca);
        Assert.Equal(0m, result.Cp);
        Assert.Equal(0, result.BctCredits);
        Assert.Equal(AcademicCoefficientsCalculator.DefaultBctTarget, result.BctTarget);
        Assert.Equal(0, result.AeroCredits);
        Assert.Equal(AcademicCoefficientsCalculator.DefaultAeroTarget, result.AeroTarget);
        Assert.Equal(0, result.TotalCredits);
        Assert.Equal(AcademicCoefficientsCalculator.DefaultTotalTarget, result.TotalTarget);
    }

    [Fact]
    public void Calculate_AllUfabcConcepts_WeightsCrAndCaByCpCreditsExcludingIndividual()
    {
        var plan = CreatePlan();

        // A=4.0 (4 CP credits), B=3.0 (3 CP credits), C=2.0 (2 CP credits),
        // D=1.0 (2 CP credits), F=0.0 (3 CP credits), O=0.0 (2 CP credits)
        // Individual credits must not affect CP credits.
        plan.AddCourse(CourseCode.From("BCN0405-15"), "Geometria Analitica", AcademicQuarter.From("2025.1"), CourseStatus.Completed, CourseGrade.A, CreditsTpei.From(3, 1, 0, 5));
        plan.AddCourse(CourseCode.From("BCM0505-15"), "Processamento da Informacao", AcademicQuarter.From("2025.1"), CourseStatus.Completed, CourseGrade.B, CreditsTpei.From(2, 1, 0, 4));
        plan.AddCourse(CourseCode.From("BCJ0204-15"), "Fenomenos Mecanicos", AcademicQuarter.From("2025.2"), CourseStatus.Completed, CourseGrade.C, CreditsTpei.From(2, 0, 0, 4));
        plan.AddCourse(CourseCode.From("BCN0404-15"), "Funcoes de Varias Variaveis", AcademicQuarter.From("2025.2"), CourseStatus.Completed, CourseGrade.D, CreditsTpei.From(2, 0, 0, 4));
        plan.AddCourse(CourseCode.From("BCJ0203-15"), "Eletromagnetismo", AcademicQuarter.From("2025.3"), CourseStatus.Failed, CourseGrade.F, CreditsTpei.From(3, 0, 0, 4));
        plan.AddCourse(CourseCode.From("ESZ0001-17"), "Introducao a Engenharia Aeroespacial", AcademicQuarter.From("2025.3"), CourseStatus.Failed, CourseGrade.O, CreditsTpei.From(2, 0, 0, 2));

        // Planned course without grade should be ignored in CR, CA, and CP
        plan.AddCourse(CourseCode.From("ESZ0002-17"), "Aerodinamica I", AcademicQuarter.From("2026.2"), CourseStatus.Planned, null, CreditsTpei.From(4, 0, 0, 4));

        var result = _calculator.Calculate(plan);

        // Weighted sum = 4*4 + 3*3 + 2*2 + 1*2 + 0*3 + 0*2 = 16 + 9 + 4 + 2 = 31
        // Total graded CP credits = 4 + 3 + 2 + 2 + 3 + 2 = 16
        // CR = CA = Round(31 / 16, 3) = 1.938
        Assert.Equal(1.938m, result.Cr);
        Assert.Equal(1.938m, result.Ca);

        // Completed credits: 4 + 3 + 2 + 2 = 11 (all BC* -> BctCredits = 11, AeroCredits = 0)
        Assert.Equal(11, result.BctCredits);
        Assert.Equal(0, result.AeroCredits);
        Assert.Equal(11, result.TotalCredits);
        Assert.Equal(Math.Round(11m / 310m, 3), result.Cp);
    }

    [Fact]
    public void Calculate_FailedThenRetakenCourse_CrIncludesAllAttemptsWhileCaUsesBestAttempt()
    {
        var plan = CreatePlan();

        // Student fails BCN0404-15 with F (0.0), then retakes and gets A (4.0)
        plan.AddCourse(CourseCode.From("BCN0404-15"), "Funcoes de Varias Variaveis", AcademicQuarter.From("2025.1"), CourseStatus.Failed, CourseGrade.F, CreditsTpei.From(4, 0, 0, 4));
        plan.AddCourse(CourseCode.From("BCN0404-15"), "Funcoes de Varias Variaveis", AcademicQuarter.From("2025.2"), CourseStatus.Completed, CourseGrade.A, CreditsTpei.From(4, 0, 0, 4));

        // Student also fails ESZA001-17 with O (0.0), then retakes and gets B (3.0)
        plan.AddCourse(CourseCode.From("ESZ0001-17"), "Introducao a Engenharia Aeroespacial", AcademicQuarter.From("2025.2"), CourseStatus.Failed, CourseGrade.O, CreditsTpei.From(2, 0, 0, 2));
        plan.AddCourse(CourseCode.From("ESZ0001-17"), "Introducao a Engenharia Aeroespacial", AcademicQuarter.From("2025.3"), CourseStatus.Completed, CourseGrade.B, CreditsTpei.From(2, 0, 0, 2));

        var result = _calculator.Calculate(plan);

        // CR: (0*4 + 4*4 + 0*2 + 3*2) / (4 + 4 + 2 + 2) = 22 / 12 = 1.833
        Assert.Equal(1.833m, result.Cr);

        // CA: best attempts only -> (4*4 + 3*2) / (4 + 2) = 22 / 6 = 3.667
        Assert.Equal(3.667m, result.Ca);

        // CP: unique completed courses -> 4 BCT + 2 Aero = 6 total
        Assert.Equal(4, result.BctCredits);
        Assert.Equal(2, result.AeroCredits);
        Assert.Equal(6, result.TotalCredits);
        Assert.Equal(Math.Round(6m / 310m, 3), result.Cp);
    }

    [Fact]
    public void Calculate_TotalCreditsExceedingTarget_CapsCpAtOne()
    {
        var plan = CreatePlan();

        plan.AddCourse(CourseCode.From("BCN0001-15"), "Bloco BCT", AcademicQuarter.From("2025.1"), CourseStatus.Completed, CourseGrade.A, CreditsTpei.From(120, 0, 0, 0));
        plan.AddCourse(CourseCode.From("ESZ0999-17"), "Bloco Aero", AcademicQuarter.From("2025.2"), CourseStatus.Completed, CourseGrade.A, CreditsTpei.From(220, 0, 0, 0));

        var result = _calculator.Calculate(plan);

        Assert.Equal(120, result.BctCredits);
        Assert.Equal(220, result.AeroCredits);
        Assert.Equal(340, result.TotalCredits);
        Assert.Equal(1.0m, result.Cp);
    }

    [Theory]
    [InlineData("A", 4.0)]
    [InlineData("b", 3.0)]
    [InlineData("C", 2.0)]
    [InlineData("d", 1.0)]
    [InlineData("F", 0.0)]
    [InlineData("o", 0.0)]
    public void CourseGrade_FromAndToNumericPoints_MapsAllUfabcConcepts(string rawGrade, decimal expectedPoints)
    {
        var grade = CourseGrade.From(rawGrade);

        Assert.Equal(rawGrade.ToUpperInvariant(), grade.Value);
        Assert.Equal(expectedPoints, grade.ToNumericPoints());
    }

    [Theory]
    [InlineData("")]
    [InlineData("E")]
    [InlineData("Z")]
    public void CourseGrade_From_RejectsInvalidConcepts(string invalidGrade)
    {
        Assert.Throws<ArgumentException>(() => CourseGrade.From(invalidGrade));
    }
}
