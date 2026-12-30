using System.Text.Json;
using PublicaPlus.SharedKernel.Application.Formatters;
using PublicaPlus.SharedKernel.Domain.Identity;
using PublicaPlus.StudyNotebook.Service.Domain.Notebook;
using Xunit;

namespace PublicaPlus.StudyNotebook.Tests.Unit;

public sealed class NotebookPageTests
{
    [Fact]
    public void Constructor_ShouldNormalizeFieldsAndApplyDefaults()
    {
        var pageId = NotebookPageId.New();
        var studentId = StudentId.New();

        var page = new NotebookPage(
            pageId,
            studentId,
            "  bcm0504  ",
            "  Teorema Fundamental do Calculo  ",
            sceneJson: "   ",
            latexBlocksJson: null,
            videoUrl: "   ",
            videoTimestampSeconds: 0,
            updatedAt: default);

        Assert.Equal(pageId, page.Id);
        Assert.Equal(studentId, page.StudentId);
        Assert.Equal("BCM0504", page.CourseCode);
        Assert.Equal("Teorema Fundamental do Calculo", page.ConceptTitle);
        Assert.Equal("{}", page.SceneJson);
        Assert.Equal("[]", page.LatexBlocksJson);
        Assert.Null(page.VideoUrl);
        Assert.Equal(0, page.VideoTimestampSeconds);
        Assert.NotEqual(default, page.UpdatedAt);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_ShouldThrowWhenCourseCodeIsEmptyOrWhitespace(string invalidCourseCode)
    {
        var exception = Assert.Throws<ArgumentException>(() => new NotebookPage(
            NotebookPageId.New(),
            StudentId.New(),
            invalidCourseCode,
            "Derivadas Parciais",
            "{}",
            "[]",
            null,
            0,
            DateTimeOffset.UtcNow));

        Assert.Equal("courseCode", exception.ParamName);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_ShouldThrowWhenConceptTitleIsEmptyOrWhitespace(string invalidConceptTitle)
    {
        var exception = Assert.Throws<ArgumentException>(() => new NotebookPage(
            NotebookPageId.New(),
            StudentId.New(),
            "BCJ0204",
            invalidConceptTitle,
            "{}",
            "[]",
            null,
            0,
            DateTimeOffset.UtcNow));

        Assert.Equal("conceptTitle", exception.ParamName);
    }

    [Fact]
    public void Constructor_ShouldThrowWhenVideoTimestampIsNegative()
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() => new NotebookPage(
            NotebookPageId.New(),
            StudentId.New(),
            "BCJ0204",
            "Leis de Newton",
            "{}",
            "[]",
            "https://www.youtube.com/watch?v=dQw4w9WgXcQ",
            -5,
            DateTimeOffset.UtcNow));

        Assert.Equal("videoTimestampSeconds", exception.ParamName);
    }

    [Fact]
    public void UpdateContent_ShouldUpdateExcalidrawSceneAndRefreshUpdatedAt()
    {
        var initialTime = DateTimeOffset.UtcNow.AddMinutes(-10);
        var page = new NotebookPage(
            NotebookPageId.New(),
            StudentId.New(),
            "BCJ0204",
            "Diagrama de Corpo Livre",
            "{}",
            "[]",
            null,
            0,
            initialTime);

        var excalidrawScene = """{"elements":[{"id":"rect-1","type":"rectangle","x":10,"y":20}],"appState":{"viewBackgroundColor":"#ffffff"}}""";

        page.UpdateContent(
            "bcj0204",
            "Diagrama de Corpo Livre - Revisado",
            $"  {excalidrawScene}  ",
            "[]",
            null,
            0);

        Assert.Equal("BCJ0204", page.CourseCode);
        Assert.Equal("Diagrama de Corpo Livre - Revisado", page.ConceptTitle);
        Assert.Equal(excalidrawScene, page.SceneJson);
        Assert.True(page.UpdatedAt >= initialTime);
    }

    [Fact]
    public void UpdateContent_ShouldUpdateLatexBlocksAndResetBlankPayloadToEmptyArray()
    {
        var page = new NotebookPage(
            NotebookPageId.New(),
            StudentId.New(),
            "BCM0504",
            "Series de Taylor",
            "{}",
            "[]",
            null,
            0,
            DateTimeOffset.UtcNow.AddMinutes(-5));

        var latexBlocks = """[{"id":"b1","latex":"\\sum_{n=0}^{\\infty} \\frac{f^{(n)}(a)}{n!}(x-a)^n"}]""";

        page.UpdateContent(
            "BCM0504",
            "Series de Taylor",
            "{}",
            $"  {latexBlocks}  ",
            null,
            0);

        Assert.Equal(latexBlocks, page.LatexBlocksJson);

        page.UpdateContent(
            "BCM0504",
            "Series de Taylor",
            "   ",
            "   ",
            null,
            0);

        Assert.Equal("{}", page.SceneJson);
        Assert.Equal("[]", page.LatexBlocksJson);
    }

    [Fact]
    public void UpdateContent_ShouldUpdateVideoTimestampBookmarkAndClearBlankUrl()
    {
        var page = new NotebookPage(
            NotebookPageId.New(),
            StudentId.New(),
            "BCN0402",
            "Transformada de Laplace",
            "{}",
            "[]",
            null,
            0,
            DateTimeOffset.UtcNow.AddMinutes(-5));

        page.UpdateContent(
            "BCN0402",
            "Transformada de Laplace",
            "{}",
            "[]",
            "  https://www.youtube.com/watch?v=laplace123  ",
            742);

        Assert.Equal("https://www.youtube.com/watch?v=laplace123", page.VideoUrl);
        Assert.Equal(742, page.VideoTimestampSeconds);

        page.UpdateContent(
            "BCN0402",
            "Transformada de Laplace",
            "{}",
            "[]",
            "   ",
            0);

        Assert.Null(page.VideoUrl);
        Assert.Equal(0, page.VideoTimestampSeconds);
    }

    [Fact]
    public void UpdateContent_ShouldThrowWhenVideoTimestampIsNegative()
    {
        var page = new NotebookPage(
            NotebookPageId.New(),
            StudentId.New(),
            "BCN0402",
            "Transformada de Laplace",
            "{}",
            "[]",
            "https://www.youtube.com/watch?v=laplace123",
            120,
            DateTimeOffset.UtcNow);

        var exception = Assert.Throws<ArgumentOutOfRangeException>(() => page.UpdateContent(
            "BCN0402",
            "Transformada de Laplace",
            "{}",
            "[]",
            "https://www.youtube.com/watch?v=laplace123",
            -1));

        Assert.Equal("videoTimestampSeconds", exception.ParamName);
    }

    [Fact]
    public void NotebookPageId_ShouldValidateAndParseGuids()
    {
        var rawGuid = Guid.NewGuid();
        var id = NotebookPageId.From(rawGuid);

        Assert.Equal(rawGuid, id.Value);
        Assert.Equal(rawGuid.ToString(), id.ToString());

        Assert.True(NotebookPageId.TryParse(rawGuid.ToString(), out var parsed));
        Assert.Equal(id, parsed);

        Assert.False(NotebookPageId.TryParse(Guid.Empty.ToString(), out _));
        Assert.False(NotebookPageId.TryParse("not-a-guid", out _));
        Assert.Throws<ArgumentException>(() => NotebookPageId.From(Guid.Empty));
    }

    [Fact]
    public void SingleValueObjectJsonConverter_ShouldSerializeAndDeserializeAsPureScalars()
    {
        var page = new NotebookPage(
            NotebookPageId.New(),
            StudentId.New(),
            "BCM0504",
            "Integrais Multiplas",
            """{"elements":[{"id":"arrow-1","type":"arrow"}]}""",
            """[{"id":"l1","latex":"\\iint_D f(x,y)\\,dA"}]""",
            "https://www.youtube.com/watch?v=integral123",
            315,
            DateTimeOffset.UtcNow);

        var json = JsonSerializer.Serialize(page, EntityOutputFormatter.JsonOptions);

        using var doc = JsonDocument.Parse(json);
        Assert.Equal(JsonValueKind.String, doc.RootElement.GetProperty("id").ValueKind);
        Assert.Equal(JsonValueKind.String, doc.RootElement.GetProperty("studentId").ValueKind);
        Assert.Equal("BCM0504", doc.RootElement.GetProperty("courseCode").GetString());
        Assert.Equal(315, doc.RootElement.GetProperty("videoTimestampSeconds").GetInt32());

        var deserialized = JsonSerializer.Deserialize<NotebookPage>(json, EntityInputFormatter.JsonOptions);

        Assert.NotNull(deserialized);
        Assert.Equal(page.Id, deserialized.Id);
        Assert.Equal(page.StudentId, deserialized.StudentId);
        Assert.Equal(page.SceneJson, deserialized.SceneJson);
        Assert.Equal(page.LatexBlocksJson, deserialized.LatexBlocksJson);
        Assert.Equal(page.VideoUrl, deserialized.VideoUrl);
        Assert.Equal(page.VideoTimestampSeconds, deserialized.VideoTimestampSeconds);
    }
}
