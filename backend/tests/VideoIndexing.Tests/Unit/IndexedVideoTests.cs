using PublicaPlus.SharedKernel.Domain.Identity;
using PublicaPlus.VideoIndexing.Service.Domain.Videos;
using Xunit;

namespace PublicaPlus.VideoIndexing.Tests.Unit;

public sealed class IndexedVideoTests
{
    [Fact]
    public void VideoIndexId_NewAndFrom_ShouldCreateValidIdentifiers()
    {
        var generated = VideoIndexId.New();
        var rawGuid = Guid.NewGuid();
        var fromGuid = VideoIndexId.From(rawGuid);

        Assert.NotEqual(Guid.Empty, generated.Value);
        Assert.Equal(rawGuid, fromGuid.Value);
        Assert.Equal(rawGuid.ToString(), fromGuid.ToString());
    }

    [Fact]
    public void VideoIndexId_From_ShouldThrowWhenGuidIsEmpty()
    {
        var exception = Assert.Throws<ArgumentException>(() => VideoIndexId.From(Guid.Empty));

        Assert.Equal("value", exception.ParamName);
    }

    [Fact]
    public void VideoIndexId_TryParse_ShouldParseValidNonEmptyGuid()
    {
        var expectedGuid = Guid.NewGuid();

        var parsed = VideoIndexId.TryParse(expectedGuid.ToString(), out var id);

        Assert.True(parsed);
        Assert.Equal(expectedGuid, id.Value);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("not-a-guid")]
    [InlineData("00000000-0000-0000-0000-000000000000")]
    public void VideoIndexId_TryParse_ShouldReturnFalseForInvalidOrEmptyValues(string? input)
    {
        var parsed = VideoIndexId.TryParse(input, out var id);

        Assert.False(parsed);
        Assert.Equal(default, id);
    }

    [Fact]
    public void Constructor_ShouldNormalizeFieldsAndDefaultUpdatedAt()
    {
        var id = VideoIndexId.New();
        var studentId = StudentId.New();

        var video = new IndexedVideo(
            id,
            studentId,
            "  bcm0504  ",
            "  Teorema Fundamental do Cálculo  ",
            "  https://youtu.be/example123  ",
            "  Aula 04 - Integrais  ",
            timestampSeconds: 0,
            note: "  Revisar exemplo aos 0s.  ",
            updatedAt: default);

        Assert.Equal(id, video.Id);
        Assert.Equal(studentId, video.StudentId);
        Assert.Equal("BCM0504", video.CourseCode);
        Assert.Equal("Teorema Fundamental do Cálculo", video.ConceptTitle);
        Assert.Equal("https://youtu.be/example123", video.VideoUrl);
        Assert.Equal("Aula 04 - Integrais", video.VideoTitle);
        Assert.Equal(0, video.TimestampSeconds);
        Assert.Equal("Revisar exemplo aos 0s.", video.Note);
        Assert.NotEqual(default, video.UpdatedAt);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_ShouldNormalizeNullOrWhitespaceNoteToEmptyAndPreserveExplicitUpdatedAt(string? note)
    {
        var updatedAt = new DateTimeOffset(2026, 12, 30, 12, 0, 0, TimeSpan.Zero);

        var video = new IndexedVideo(
            VideoIndexId.New(),
            StudentId.New(),
            "BCM0504",
            "Limites",
            "https://youtu.be/limites",
            "Aula de Limites",
            timestampSeconds: 185,
            note: note,
            updatedAt: updatedAt);

        Assert.Equal(string.Empty, video.Note);
        Assert.Equal(185, video.TimestampSeconds);
        Assert.Equal(updatedAt, video.UpdatedAt);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_ShouldThrowWhenCourseCodeIsEmptyOrWhitespace(string invalidCourseCode)
    {
        var exception = Assert.Throws<ArgumentException>(() => new IndexedVideo(
            VideoIndexId.New(),
            StudentId.New(),
            invalidCourseCode,
            "Derivadas",
            "https://youtu.be/derivadas",
            "Aula 02",
            timestampSeconds: 42,
            note: null,
            updatedAt: default));

        Assert.Equal("courseCode", exception.ParamName);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_ShouldThrowWhenConceptTitleIsEmptyOrWhitespace(string invalidConceptTitle)
    {
        var exception = Assert.Throws<ArgumentException>(() => new IndexedVideo(
            VideoIndexId.New(),
            StudentId.New(),
            "BCM0504",
            invalidConceptTitle,
            "https://youtu.be/derivadas",
            "Aula 02",
            timestampSeconds: 42,
            note: null,
            updatedAt: default));

        Assert.Equal("conceptTitle", exception.ParamName);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_ShouldThrowWhenVideoUrlIsEmptyOrWhitespace(string invalidVideoUrl)
    {
        var exception = Assert.Throws<ArgumentException>(() => new IndexedVideo(
            VideoIndexId.New(),
            StudentId.New(),
            "BCM0504",
            "Derivadas",
            invalidVideoUrl,
            "Aula 02",
            timestampSeconds: 42,
            note: null,
            updatedAt: default));

        Assert.Equal("videoUrl", exception.ParamName);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_ShouldThrowWhenVideoTitleIsEmptyOrWhitespace(string invalidVideoTitle)
    {
        var exception = Assert.Throws<ArgumentException>(() => new IndexedVideo(
            VideoIndexId.New(),
            StudentId.New(),
            "BCM0504",
            "Derivadas",
            "https://youtu.be/derivadas",
            invalidVideoTitle,
            timestampSeconds: 42,
            note: null,
            updatedAt: default));

        Assert.Equal("videoTitle", exception.ParamName);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(-600)]
    public void Constructor_ShouldThrowWhenTimestampSecondsIsNegative(int negativeTimestamp)
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() => new IndexedVideo(
            VideoIndexId.New(),
            StudentId.New(),
            "BCM0504",
            "Derivadas",
            "https://youtu.be/derivadas",
            "Aula 02",
            timestampSeconds: negativeTimestamp,
            note: "Nota",
            updatedAt: default));

        Assert.Equal("timestampSeconds", exception.ParamName);
    }

    [Fact]
    public void UpdateDetails_ShouldUpdateNormalizedFieldsAndRefreshUpdatedAt()
    {
        var id = VideoIndexId.New();
        var studentId = StudentId.New();
        var initialUpdatedAt = new DateTimeOffset(2025, 1, 1, 0, 0, 0, TimeSpan.Zero);

        var video = new IndexedVideo(
            id,
            studentId,
            "BCM0504",
            "Limites",
            "https://youtu.be/old",
            "Aula Antiga",
            timestampSeconds: 30,
            note: "Nota antiga",
            updatedAt: initialUpdatedAt);

        video.UpdateDetails(
            "  mcta015  ",
            "  Árvores Balanceadas  ",
            "  https://youtu.be/new  ",
            "  Aula Nova  ",
            timestampSeconds: 245,
            note: "  Nota atualizada  ");

        Assert.Equal(id, video.Id);
        Assert.Equal(studentId, video.StudentId);
        Assert.Equal("MCTA015", video.CourseCode);
        Assert.Equal("Árvores Balanceadas", video.ConceptTitle);
        Assert.Equal("https://youtu.be/new", video.VideoUrl);
        Assert.Equal("Aula Nova", video.VideoTitle);
        Assert.Equal(245, video.TimestampSeconds);
        Assert.Equal("Nota atualizada", video.Note);
        Assert.True(video.UpdatedAt > initialUpdatedAt);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void UpdateDetails_ShouldClearNoteWhenNullOrWhitespace(string? note)
    {
        var video = CreateValidVideo();

        video.UpdateDetails(
            "BCM0504",
            "Integrais",
            "https://youtu.be/integrais",
            "Aula 05",
            timestampSeconds: 90,
            note: note);

        Assert.Equal(string.Empty, video.Note);
    }

    [Theory]
    [InlineData("", "Concept", "https://youtu.be/v", "Title", "courseCode")]
    [InlineData("   ", "Concept", "https://youtu.be/v", "Title", "courseCode")]
    [InlineData("BCM0504", "", "https://youtu.be/v", "Title", "conceptTitle")]
    [InlineData("BCM0504", "   ", "https://youtu.be/v", "Title", "conceptTitle")]
    [InlineData("BCM0504", "Concept", "", "Title", "videoUrl")]
    [InlineData("BCM0504", "Concept", "   ", "Title", "videoUrl")]
    [InlineData("BCM0504", "Concept", "https://youtu.be/v", "", "videoTitle")]
    [InlineData("BCM0504", "Concept", "https://youtu.be/v", "   ", "videoTitle")]
    public void UpdateDetails_ShouldThrowWhenRequiredFieldsAreInvalid(
        string courseCode,
        string conceptTitle,
        string videoUrl,
        string videoTitle,
        string expectedParamName)
    {
        var video = CreateValidVideo();

        var exception = Assert.Throws<ArgumentException>(() => video.UpdateDetails(
            courseCode,
            conceptTitle,
            videoUrl,
            videoTitle,
            timestampSeconds: 60,
            note: "Nota"));

        Assert.Equal(expectedParamName, exception.ParamName);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(-120)]
    public void UpdateDetails_ShouldRejectNegativeTimestampWithoutMutatingState(int negativeTimestamp)
    {
        var video = CreateValidVideo();

        var exception = Assert.Throws<ArgumentOutOfRangeException>(() => video.UpdateDetails(
            "MCTA015",
            "Novo Conceito",
            "https://youtu.be/novo",
            "Novo Título",
            timestampSeconds: negativeTimestamp,
            note: "Nova nota"));

        Assert.Equal("timestampSeconds", exception.ParamName);
        Assert.Equal("BCM0504", video.CourseCode);
        Assert.Equal("Derivadas", video.ConceptTitle);
        Assert.Equal("https://youtu.be/derivadas", video.VideoUrl);
        Assert.Equal("Aula 02", video.VideoTitle);
        Assert.Equal(42, video.TimestampSeconds);
        Assert.Equal("Nota inicial", video.Note);
    }

    private static IndexedVideo CreateValidVideo()
    {
        return new IndexedVideo(
            VideoIndexId.New(),
            StudentId.New(),
            "BCM0504",
            "Derivadas",
            "https://youtu.be/derivadas",
            "Aula 02",
            timestampSeconds: 42,
            note: "Nota inicial",
            updatedAt: new DateTimeOffset(2026, 1, 1, 10, 0, 0, TimeSpan.Zero));
    }
}
