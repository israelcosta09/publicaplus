using PublicaPlus.CourseCuration.Service.Domain.Courses;
using PublicaPlus.SharedKernel.Domain.Identity;
using Xunit;

namespace PublicaPlus.CourseCuration.Tests.Unit;

public sealed class CuratedCourseTests
{
    [Fact]
    public void Constructor_TrimsFieldsAndDefaultsSyllabusSourceAndCreatedAt()
    {
        var courseId = CuratedCourseId.New();
        var studentId = StudentId.New();

        var course = new CuratedCourse(
            courseId,
            studentId,
            "  BCN0404-15  ",
            "  Funcoes de Varias Variaveis  ",
            "  2026.2  ",
            default,
            default);

        Assert.Equal(courseId, course.Id);
        Assert.Equal(studentId, course.StudentId);
        Assert.Equal("BCN0404-15", course.CourseCode);
        Assert.Equal("Funcoes de Varias Variaveis", course.CourseName);
        Assert.Equal("2026.2", course.Quarter);
        Assert.Equal(SyllabusSource.Manual, course.SyllabusSource);
        Assert.NotEqual(default, course.CreatedAt);
        Assert.Empty(course.Concepts);
        Assert.Empty(course.EmittedEvents);
    }

    [Theory]
    [InlineData("", "Calculo", "2026.2")]
    [InlineData("   ", "Calculo", "2026.2")]
    [InlineData("BCN0404-15", "", "2026.2")]
    [InlineData("BCN0404-15", "   ", "2026.2")]
    [InlineData("BCN0404-15", "Calculo", "")]
    [InlineData("BCN0404-15", "Calculo", "   ")]
    public void Constructor_RejectsMissingRequiredFields(string code, string name, string quarter)
    {
        Assert.Throws<ArgumentException>(() => new CuratedCourse(
            CuratedCourseId.New(),
            StudentId.New(),
            code,
            name,
            quarter,
            SyllabusSource.Text,
            DateTimeOffset.UtcNow));
    }

    [Fact]
    public void Launch_EmitsCourseCuratedEventAndAttachesConcepts()
    {
        var courseId = CuratedCourseId.New();
        var studentId = StudentId.New();
        var createdAt = new DateTimeOffset(2026, 6, 1, 12, 0, 0, TimeSpan.Zero);
        var conceptA = new CourseConcept(default, default, default, "  Limites e Continuidade  ", 0, true);
        var conceptB = new CourseConcept(default, default, default, "Derivadas Parciais", 1, false);

        var course = new CuratedCourse(
            courseId,
            studentId,
            "BCN0404-15",
            "Funcoes de Varias Variaveis",
            "2026.2",
            SyllabusSource.Pdf,
            createdAt,
            [conceptA, conceptB]);

        course.Launch();

        var emitted = Assert.Single(course.EmittedEvents);
        Assert.Equal(courseId, emitted.CuratedCourseId);
        Assert.Equal(studentId, emitted.StudentId);
        Assert.Equal("BCN0404-15", emitted.CourseCode);
        Assert.Equal("Funcoes de Varias Variaveis", emitted.CourseName);
        Assert.Equal("2026.2", emitted.Quarter);
        Assert.Equal(SyllabusSource.Pdf, emitted.SyllabusSource);
        Assert.Equal(createdAt, emitted.OccurredAt);

        Assert.Equal(2, course.Concepts.Count);
        Assert.All(course.Concepts, concept =>
        {
            Assert.NotEqual(Guid.Empty, concept.Id.Value);
            Assert.Equal(courseId, concept.CuratedCourseId);
            Assert.Equal(studentId, concept.StudentId);
        });
        Assert.Equal("Limites e Continuidade", course.Concepts[0].Title);
    }

    [Fact]
    public void Launch_RejectsEmptyCuratedCourseIdOrEmptyStudentId()
    {
        var missingCourseId = new CuratedCourse(
            default,
            StudentId.New(),
            "BCN0404-15",
            "Funcoes de Varias Variaveis",
            "2026.2",
            SyllabusSource.Manual,
            DateTimeOffset.UtcNow);

        Assert.Throws<ArgumentException>(() => missingCourseId.Launch());

        var missingStudentId = new CuratedCourse(
            CuratedCourseId.New(),
            default,
            "BCN0404-15",
            "Funcoes de Varias Variaveis",
            "2026.2",
            SyllabusSource.Manual,
            DateTimeOffset.UtcNow);

        Assert.Throws<ArgumentException>(() => missingStudentId.Launch());
    }

    [Fact]
    public void Update_ModifiesCourseMetadataAndValidatesInvariants()
    {
        var course = new CuratedCourse(
            CuratedCourseId.New(),
            StudentId.New(),
            "BCN0404-15",
            "Funcoes de Varias Variaveis",
            "2026.2",
            SyllabusSource.Manual,
            DateTimeOffset.UtcNow);

        course.Update("  BCN0407-15 ", " Funcoes de Uma Variavel ", " 2026.3 ", new SyllabusSource("ai"));

        Assert.Equal("BCN0407-15", course.CourseCode);
        Assert.Equal("Funcoes de Uma Variavel", course.CourseName);
        Assert.Equal("2026.3", course.Quarter);
        Assert.Equal(SyllabusSource.Ai, course.SyllabusSource);

        Assert.Throws<ArgumentException>(() => course.Update("", "Valid", "2026.3", SyllabusSource.Text));
        Assert.Throws<ArgumentException>(() => course.Update("BCN0407-15", " ", "2026.3", SyllabusSource.Text));
        Assert.Throws<ArgumentException>(() => course.Update("BCN0407-15", "Valid", "", SyllabusSource.Text));
        Assert.Throws<ArgumentException>(() => course.Update("BCN0407-15", "Valid", "2026.3", new SyllabusSource("UNKNOWN")));
    }

    [Fact]
    public void CourseConcept_EnforcesInvariantsAndUpdatesState()
    {
        var concept = new CourseConcept(default, default, default, "  Vetores no R3  ", -5, false);

        Assert.NotEqual(Guid.Empty, concept.Id.Value);
        Assert.Equal("Vetores no R3", concept.Title);
        Assert.Equal(0, concept.OrderIndex);
        Assert.False(concept.Confirmed);

        concept.Update("  Produto Escalar e Vetorial ", 3, true);
        Assert.Equal("Produto Escalar e Vetorial", concept.Title);
        Assert.Equal(3, concept.OrderIndex);
        Assert.True(concept.Confirmed);

        concept.Update("Retas e Planos", -2, false);
        Assert.Equal(0, concept.OrderIndex);
        Assert.False(concept.Confirmed);

        Assert.Throws<ArgumentException>(() => new CourseConcept(default, default, default, "   ", 0, false));
        Assert.Throws<ArgumentException>(() => concept.Update("", 1, true));
    }

    [Fact]
    public void ValueObjects_ValidateAndNormalizeValues()
    {
        Assert.Equal(SyllabusSource.Manual, SyllabusSource.From("manual"));
        Assert.Equal(SyllabusSource.Text, SyllabusSource.From("  TEXT "));
        Assert.Equal(SyllabusSource.Pdf, SyllabusSource.From("Pdf"));
        Assert.Equal(SyllabusSource.Ai, SyllabusSource.From("ai"));
        Assert.Throws<ArgumentException>(() => SyllabusSource.From(""));
        Assert.Throws<ArgumentException>(() => SyllabusSource.From("CSV"));

        var guid = Guid.NewGuid();
        Assert.Equal(guid, CuratedCourseId.From(guid).Value);
        Assert.True(CuratedCourseId.TryParse(guid.ToString(), out var parsedCourseId));
        Assert.Equal(guid, parsedCourseId.Value);
        Assert.False(CuratedCourseId.TryParse(Guid.Empty.ToString(), out _));
        Assert.Throws<ArgumentException>(() => CuratedCourseId.From(Guid.Empty));

        Assert.Equal(guid, CourseConceptId.From(guid).Value);
        Assert.True(CourseConceptId.TryParse(guid.ToString(), out var parsedConceptId));
        Assert.Equal(guid, parsedConceptId.Value);
        Assert.False(CourseConceptId.TryParse("not-a-guid", out _));
        Assert.Throws<ArgumentException>(() => CourseConceptId.From(Guid.Empty));
    }
}
