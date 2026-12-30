using PublicaPlus.DegreePlanning.Service.Domain.Planning;
using PublicaPlus.SharedKernel.Domain.Identity;
using Xunit;

namespace PublicaPlus.DegreePlanning.Tests.Unit;

public sealed class DegreePlanTests
{
    [Fact]
    public void CompleteOnboarding_EmitsDegreePlanCreatedEventAndBindsCourses()
    {
        var planId = DegreePlanId.New();
        var studentId = StudentId.New();
        var plan = new DegreePlan(
            planId,
            studentId,
            InterdisciplinaryDegree.Bct,
            "Ciencia da Computacao",
            AcademicQuarter.From("2026.2"),
            OnboardingMode.Manual,
            DateTimeOffset.UtcNow,
            null,
            []);

        plan.AddCourse(
            CourseCode.From("BCN0404-15"),
            "Funcoes de Varias Variaveis",
            AcademicQuarter.From("2026.2"),
            CourseStatus.Planned,
            null,
            CreditsTpei.From(4, 0, 0, 4));

        plan.CompleteOnboarding();

        Assert.Single(plan.EmittedEvents);
        var createdEvent = plan.EmittedEvents[0];
        Assert.Equal(planId.Value, createdEvent.DegreePlanId);
        Assert.Equal(studentId.Value, createdEvent.StudentId);
        Assert.Equal(InterdisciplinaryDegree.Bct.Value, createdEvent.InterdisciplinaryDegree);
        Assert.Equal("2026.2", createdEvent.CurrentQuarter);
        Assert.Equal(OnboardingMode.Manual.Value, createdEvent.OnboardingMode);

        Assert.Single(plan.Courses);
        Assert.Equal(planId, plan.Courses[0].DegreePlanId);
        Assert.Equal(studentId, plan.Courses[0].StudentId);
    }

    [Fact]
    public void CreditsTpei_ComputesCpCreditsAndRejectsNegativeValues()
    {
        var credits = CreditsTpei.From(4, 2, 1, 5);

        Assert.Equal(7, credits.CpCredits);
        Assert.Equal(5, credits.Individual);

        Assert.Throws<ArgumentException>(() => CreditsTpei.From(-1, 0, 0, 4));
    }

    [Fact]
    public void SigaaTranscriptParser_StripsLgpdPersonalData()
    {
        var parser = new SigaaTranscriptParser();
        var rawTranscript = """
            UNIVERSIDADE FEDERAL DO ABC - HISTORICO ESCOLAR
            Matricula: 11202312345
            CPF: 123.456.789-00
            RG: 12.345.678-9
            Data de Nascimento: 15/08/2002
            2025.1 BCN0405-15 Geometria Analitica A APR
            """;

        var sanitized = parser.StripPersonalData(rawTranscript);

        Assert.DoesNotContain("123.456.789-00", sanitized);
        Assert.DoesNotContain("12.345.678-9", sanitized);
        Assert.DoesNotContain("11202312345", sanitized);
        Assert.DoesNotContain("15/08/2002", sanitized);
        Assert.Contains("BCN0405-15", sanitized);
    }

    [Fact]
    public void SigaaTranscriptParser_ExtractsCompletedAndFailedCoursesAndPopulatesRecommendedPlanned()
    {
        var parser = new SigaaTranscriptParser();
        var studentId = StudentId.New();
        var rawTranscript = """
            CPF: 123.456.789-00
            RG: 12.345.678-X
            Data de Nascimento: 01/01/2001
            Matricula: 11202499999
            2025.1 BCN0405-15 Geometria Analitica A APR
            2025.2 BCM0505-15 Processamento da Informacao B APR
            2025.3 BCJ0203-15 Eletromagnetismo F REPF
            """;

        var plan = parser.ParseToDegreePlan(
            studentId,
            InterdisciplinaryDegree.Bct,
            "Ciencia da Computacao",
            AcademicQuarter.From("2026.2"),
            rawTranscript);

        Assert.Equal(OnboardingMode.SigaaPdf, plan.OnboardingMode);
        Assert.Single(plan.EmittedEvents);

        var ga = Assert.Single(plan.Courses, c => c.CourseCode.Value == "BCN0405-15");
        Assert.Equal(CourseStatus.Completed, ga.Status);
        Assert.Equal(CourseGrade.A, ga.Grade);

        var pi = Assert.Single(plan.Courses, c => c.CourseCode.Value == "BCM0505-15");
        Assert.Equal(CourseStatus.Completed, pi.Status);
        Assert.Equal(CourseGrade.B, pi.Grade);

        var em = Assert.Single(plan.Courses, c => c.CourseCode.Value == "BCJ0203-15");
        Assert.Equal(CourseStatus.Failed, em.Status);
        Assert.Equal(CourseGrade.F, em.Grade);

        // Recommended courses not yet completed should be added as PLANNED for 2026.2
        var plannedCourses = plan.Courses.Where(c => c.Status == CourseStatus.Planned).ToList();
        Assert.Contains(plannedCourses, c => c.CourseCode.Value == "BIS0003-15" && c.Quarter.Value == "2026.2");
        Assert.Contains(plannedCourses, c => c.CourseCode.Value == "BCN0404-15" && c.Quarter.Value == "2026.2");
        Assert.Contains(plannedCourses, c => c.CourseCode.Value == "BCL0306-15" && c.Quarter.Value == "2026.2");
        Assert.Contains(plannedCourses, c => c.CourseCode.Value == "BCN0407-15" && c.Quarter.Value == "2026.2");
        Assert.Contains(plannedCourses, c => c.CourseCode.Value == "BIR0004-15" && c.Quarter.Value == "2026.2");
    }

    [Fact]
    public void SigaaTranscriptParser_NeverAssignsHistoricalPdfCoursesToCurrentQuarter()
    {
        var parser = new SigaaTranscriptParser();
        var studentId = StudentId.New();
        var rawTranscript = """
            HISTORICO ESCOLAR SIGAA - UFABC
            APR BIS0005-15 OBR 4 48 100 A
            REP BIS0003-15 OBR 4 48 50 F
            APR BCM0504-15 OBR 4 48 100 B
            REPF BCN0404-15 OBR 4 48 40 O
            """;

        var plan = parser.ParseToDegreePlan(
            studentId,
            InterdisciplinaryDegree.Bct,
            "Engenharia Aeroespacial",
            AcademicQuarter.From("2026.2"),
            rawTranscript);

        var historicalCourses = plan.Courses.Where(c => c.Status != CourseStatus.Planned).ToList();
        Assert.Equal(4, historicalCourses.Count);
        Assert.All(historicalCourses, c => Assert.Equal("2026.1", c.Quarter.Value));

        var currentQuarterCourses = plan.Courses.Where(c => c.Quarter.Value == "2026.2").ToList();
        Assert.NotEmpty(currentQuarterCourses);
        Assert.All(currentQuarterCourses, c => Assert.Equal(CourseStatus.Planned, c.Status));
    }

    [Fact]
    public void SigaaTranscriptParser_IgnoresHeaderQuartersAndExtractsExactCourseQuarters()
    {
        var parser = new SigaaTranscriptParser();
        var studentId = StudentId.New();
        var rawTranscript = """
            Curriculo: BCT 2022 - 2023.1
            Periodo Letivo Atual: 2026.3
            Trancamentos: 2025.3
            Componentes Curriculares Cursados/Cursando
            2023.2 BASE EXPERIMENTAL APR BCS0001-15 OBR 3 36 0 B
            2023.3 FENOMENOS MECANICOS APR BCJ0204-15 OBR 5 60 0 C
            2024.1 FENOMENOS TERMICOS APR BCJ0205-15 OBR 4 48 0 C
            """;

        var plan = parser.ParseToDegreePlan(
            studentId,
            InterdisciplinaryDegree.Bct,
            "Engenharia Aeroespacial",
            AcademicQuarter.From("2027.1"),
            rawTranscript);

        Assert.Equal("2023.2", plan.Courses.Single(c => c.CourseCode.Value == "BCS0001-15").Quarter.Value);
        Assert.Equal("2023.3", plan.Courses.Single(c => c.CourseCode.Value == "BCJ0204-15").Quarter.Value);
        Assert.Equal("2024.1", plan.Courses.Single(c => c.CourseCode.Value == "BCJ0205-15").Quarter.Value);
        Assert.DoesNotContain(plan.Courses, c => c.Quarter.Value == "2025.3");
    }
}
