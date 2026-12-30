using PublicaPlus.SharedKernel.Domain.Identity;
using PublicaPlus.StudyNotebook.Service.Domain.Notebook;
using PublicaPlus.StudyNotebook.Service.Domain.VideoBookmarks;
using Xunit;

namespace PublicaPlus.StudyNotebook.Tests.Unit;

public sealed class VideoBookmarkTests
{
    [Fact]
    public void Constructor_ShouldNormalizeFieldsAndApplyDefaults()
    {
        var id = VideoBookmarkId.New();
        var studentId = StudentId.New();
        var pageId = NotebookPageId.New();

        var bookmark = new VideoBookmark(
            id,
            studentId,
            pageId,
            "  bcm0504  ",
            "  https://www.youtube.com/watch?v=abc123  ",
            "  Teorema Fundamental do Cálculo  ",
            timestampSeconds: 185,
            conceptNote: "  Revisar demonstração geométrica.  ",
            createdAt: default,
            updatedAt: default);

        Assert.Equal(id, bookmark.Id);
        Assert.Equal(studentId, bookmark.StudentId);
        Assert.Equal(pageId, bookmark.NotebookPageId);
        Assert.Equal("BCM0504", bookmark.CourseCode);
        Assert.Equal("https://www.youtube.com/watch?v=abc123", bookmark.VideoUrl);
        Assert.Equal("Teorema Fundamental do Cálculo", bookmark.Title);
        Assert.Equal(185, bookmark.TimestampSeconds);
        Assert.Equal("Revisar demonstração geométrica.", bookmark.ConceptNote);
        Assert.NotEqual(default, bookmark.CreatedAt);
        Assert.NotEqual(default, bookmark.UpdatedAt);
    }

    [Fact]
    public void Constructor_ShouldNormalizeWhitespaceConceptNoteToEmptyString()
    {
        var bookmark = new VideoBookmark(
            VideoBookmarkId.New(),
            StudentId.New(),
            notebookPageId: null,
            "BCJ0204",
            "https://youtu.be/xyz789",
            "Diagrama de corpo livre",
            timestampSeconds: 0,
            conceptNote: "   ",
            createdAt: DateTimeOffset.UtcNow,
            updatedAt: DateTimeOffset.UtcNow);

        Assert.Null(bookmark.NotebookPageId);
        Assert.Equal(0, bookmark.TimestampSeconds);
        Assert.Equal(string.Empty, bookmark.ConceptNote);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_ShouldThrowWhenCourseCodeIsEmptyOrWhitespace(string invalidCourseCode)
    {
        var exception = Assert.Throws<ArgumentException>(() => new VideoBookmark(
            VideoBookmarkId.New(),
            StudentId.New(),
            null,
            invalidCourseCode,
            "https://youtu.be/xyz789",
            "Título válido",
            10,
            null,
            default,
            default));

        Assert.Equal("courseCode", exception.ParamName);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_ShouldThrowWhenVideoUrlIsEmptyOrWhitespace(string invalidVideoUrl)
    {
        var exception = Assert.Throws<ArgumentException>(() => new VideoBookmark(
            VideoBookmarkId.New(),
            StudentId.New(),
            null,
            "BCM0504",
            invalidVideoUrl,
            "Título válido",
            10,
            null,
            default,
            default));

        Assert.Equal("videoUrl", exception.ParamName);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_ShouldThrowWhenTitleIsEmptyOrWhitespace(string invalidTitle)
    {
        var exception = Assert.Throws<ArgumentException>(() => new VideoBookmark(
            VideoBookmarkId.New(),
            StudentId.New(),
            null,
            "BCM0504",
            "https://youtu.be/xyz789",
            invalidTitle,
            10,
            null,
            default,
            default));

        Assert.Equal("title", exception.ParamName);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(-300)]
    public void Constructor_ShouldThrowWhenTimestampSecondsIsNegative(int invalidTimestamp)
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() => new VideoBookmark(
            VideoBookmarkId.New(),
            StudentId.New(),
            null,
            "BCM0504",
            "https://youtu.be/xyz789",
            "Título válido",
            invalidTimestamp,
            null,
            default,
            default));

        Assert.Equal("timestampSeconds", exception.ParamName);
    }

    [Fact]
    public void UpdateDetails_ShouldUpdateNormalizedFieldsAndRefreshUpdatedAt()
    {
        var initialTime = DateTimeOffset.UtcNow.AddMinutes(-5);
        var bookmark = new VideoBookmark(
            VideoBookmarkId.New(),
            StudentId.New(),
            null,
            "BCM0504",
            "https://youtu.be/initial",
            "Título inicial",
            30,
            "Nota inicial",
            initialTime,
            initialTime);

        var newPageId = NotebookPageId.New();
        bookmark.UpdateDetails(
            newPageId,
            "  bcj0204  ",
            "  https://youtu.be/updated  ",
            "  Título atualizado  ",
            420,
            "  Nota atualizada  ");

        Assert.Equal(newPageId, bookmark.NotebookPageId);
        Assert.Equal("BCJ0204", bookmark.CourseCode);
        Assert.Equal("https://youtu.be/updated", bookmark.VideoUrl);
        Assert.Equal("Título atualizado", bookmark.Title);
        Assert.Equal(420, bookmark.TimestampSeconds);
        Assert.Equal("Nota atualizada", bookmark.ConceptNote);
        Assert.True(bookmark.UpdatedAt > initialTime);
    }

    [Fact]
    public void UpdateDetails_ShouldThrowWhenInvariantsAreViolated()
    {
        var bookmark = new VideoBookmark(
            VideoBookmarkId.New(),
            StudentId.New(),
            null,
            "BCM0504",
            "https://youtu.be/initial",
            "Título inicial",
            30,
            null,
            DateTimeOffset.UtcNow,
            DateTimeOffset.UtcNow);

        Assert.Equal("courseCode", Assert.Throws<ArgumentException>(() =>
            bookmark.UpdateDetails(null, " ", "https://youtu.be/a", "Título", 10, null)).ParamName);
        Assert.Equal("videoUrl", Assert.Throws<ArgumentException>(() =>
            bookmark.UpdateDetails(null, "BCM0504", " ", "Título", 10, null)).ParamName);
        Assert.Equal("title", Assert.Throws<ArgumentException>(() =>
            bookmark.UpdateDetails(null, "BCM0504", "https://youtu.be/a", " ", 10, null)).ParamName);
        Assert.Equal("timestampSeconds", Assert.Throws<ArgumentOutOfRangeException>(() =>
            bookmark.UpdateDetails(null, "BCM0504", "https://youtu.be/a", "Título", -5, null)).ParamName);
    }

    [Fact]
    public void VideoBookmarkId_ShouldValidateAndParseGuids()
    {
        var rawGuid = Guid.NewGuid();
        var id = VideoBookmarkId.From(rawGuid);

        Assert.Equal(rawGuid, id.Value);
        Assert.Equal(rawGuid.ToString(), id.ToString());
        Assert.True(VideoBookmarkId.TryParse(rawGuid.ToString(), out var parsed));
        Assert.Equal(id, parsed);

        Assert.False(VideoBookmarkId.TryParse(Guid.Empty.ToString(), out _));
        Assert.False(VideoBookmarkId.TryParse("not-a-guid", out _));
        Assert.Throws<ArgumentException>(() => VideoBookmarkId.From(Guid.Empty));
    }
}
