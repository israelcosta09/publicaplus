using PublicaPlus.CurriculumCatalog.Service.Domain.Courses;
using Xunit;

namespace PublicaPlus.CurriculumCatalog.Tests.Unit;

public sealed class CatalogCourseTests
{
    [Fact]
    public void CreditsTpei_ComputesCpCreditsAsTheoryPlusPracticePlusExtension()
    {
        var credits = new CreditsTpei(theory: 4, practice: 1, extension: 2, individual: 6);

        Assert.Equal(7, credits.CpCredits);
        Assert.Equal("4-1-2-6", credits.ToString());
    }

    [Fact]
    public void CreditsTpei_ThrowsWhenAnyComponentIsNegative()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new CreditsTpei(-1, 0, 0, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => new CreditsTpei(0, -1, 0, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => new CreditsTpei(0, 0, -1, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => new CreditsTpei(0, 0, 0, -1));
    }

    [Fact]
    public void CourseCode_NormalizesToTrimmedUppercase()
    {
        var code = CourseCode.From("  bcn0402-15  ");

        Assert.Equal("BCN0402-15", code.Value);
        Assert.Equal("BCN0402-15", code.ToString());
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void CourseCode_ThrowsWhenEmptyOrWhitespace(string raw)
    {
        Assert.Throws<ArgumentException>(() => CourseCode.From(raw));
    }

    [Theory]
    [InlineData("mandatory_bct", "MANDATORY_BCT")]
    [InlineData("MANDATORY_AERO", "MANDATORY_AERO")]
    [InlineData("common_engineering", "COMMON_ENGINEERING")]
    [InlineData("limited_option", "LIMITED_OPTION")]
    [InlineData("free_option", "FREE_OPTION")]
    [InlineData("integrating_component", "INTEGRATING_COMPONENT")]
    public void CourseCategory_FromAcceptsAllAllowedCategories(string input, string expected)
    {
        var category = CourseCategory.From(input);

        Assert.Equal(expected, category.Code);
    }

    [Fact]
    public void CourseCategory_FromThrowsForInvalidCategory()
    {
        Assert.Throws<ArgumentException>(() => CourseCategory.From("UNKNOWN_CATEGORY"));
    }

    [Fact]
    public void CatalogCourse_ConstructsValidAggregateRoot()
    {
        var course = new CatalogCourse(
            CourseId.New(),
            CourseCode.From("esae005-23"),
            "  Aerodinamica I  ",
            CourseCategory.MandatoryAero,
            new CreditsTpei(4, 0, 0, 4),
            offeredQ1: false,
            offeredQ2: true,
            offeredQ3: false,
            reallocationPriority: 2,
            courseClassifications: "Aerospace Engineering Mandatory",
            syllabus: "Escoamento potencial incompressivel.");

        Assert.Equal("ESAE005-23", course.Code.Value);
        Assert.Equal("Aerodinamica I", course.Name);
        Assert.Equal(4, course.Credits.CpCredits);
        Assert.True(course.OfferedQ2);
        Assert.False(course.OfferedQ1);
    }
}
