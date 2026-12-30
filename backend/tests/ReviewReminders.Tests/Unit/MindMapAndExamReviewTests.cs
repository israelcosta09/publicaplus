using System.Text.Json;
using PublicaPlus.ReviewReminders.Service.Domain.ExamReview;
using PublicaPlus.ReviewReminders.Service.Domain.MindMap;
using PublicaPlus.SharedKernel.Application.Formatters;
using PublicaPlus.SharedKernel.Domain.Identity;
using Xunit;

namespace PublicaPlus.ReviewReminders.Tests.Unit;

public sealed class MindMapAndExamReviewTests
{
    [Fact]
    public void MindMapNode_ConstructorAndLaunch_ShouldNormalizeFieldsAndValidateIdentifiers()
    {
        var nodeId = MindMapNodeId.New();
        var parentId = MindMapNodeId.New();
        var studentId = StudentId.New();

        var node = new MindMapNode(
            nodeId,
            studentId,
            "  bct101  ",
            "  Derivatives and Chain Rule  ",
            parentId,
            default,
            "  Review implicit differentiation.  ",
            updatedAt: default);

        node.Launch();

        Assert.Equal(nodeId, node.Id);
        Assert.Equal(studentId, node.StudentId);
        Assert.Equal("BCT101", node.CourseCode);
        Assert.Equal("Derivatives and Chain Rule", node.ConceptTitle);
        Assert.Equal(parentId, node.ParentNodeId);
        Assert.Equal(MasteryStatus.InProgress, node.MasteryStatus);
        Assert.Equal("Review implicit differentiation.", node.Notes);
        Assert.NotEqual(default, node.UpdatedAt);
    }

    [Fact]
    public void MindMapNode_Constructor_ShouldNormalizeEmptyParentNodeIdToNull()
    {
        var node = new MindMapNode(
            MindMapNodeId.New(),
            StudentId.New(),
            "BCT101",
            "Limits",
            new MindMapNodeId(Guid.Empty),
            MasteryStatus.Gap,
            notes: null,
            updatedAt: default);

        Assert.Null(node.ParentNodeId);
        Assert.Equal(MasteryStatus.Gap, node.MasteryStatus);
        Assert.Equal(string.Empty, node.Notes);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void MindMapNode_Constructor_ShouldThrowWhenCourseCodeIsInvalid(string invalidCourseCode)
    {
        var exception = Assert.Throws<ArgumentException>(() => new MindMapNode(
            MindMapNodeId.New(),
            StudentId.New(),
            invalidCourseCode,
            "Valid Concept",
            parentNodeId: null,
            MasteryStatus.InProgress,
            notes: null,
            updatedAt: default));

        Assert.Equal("courseCode", exception.ParamName);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void MindMapNode_Constructor_ShouldThrowWhenConceptTitleIsInvalid(string invalidTitle)
    {
        var exception = Assert.Throws<ArgumentException>(() => new MindMapNode(
            MindMapNodeId.New(),
            StudentId.New(),
            "BCT101",
            invalidTitle,
            parentNodeId: null,
            MasteryStatus.InProgress,
            notes: null,
            updatedAt: default));

        Assert.Equal("conceptTitle", exception.ParamName);
    }

    [Fact]
    public void MindMapNode_Launch_ShouldThrowWhenIdIsEmpty()
    {
        var node = new MindMapNode(
            new MindMapNodeId(Guid.Empty),
            StudentId.New(),
            "BCT101",
            "Integrals",
            parentNodeId: null,
            MasteryStatus.InProgress,
            notes: null,
            updatedAt: default);

        var exception = Assert.Throws<ArgumentException>(node.Launch);

        Assert.Equal("Id", exception.ParamName);
    }

    [Fact]
    public void MindMapNode_Launch_ShouldThrowWhenStudentIdIsEmpty()
    {
        var node = new MindMapNode(
            MindMapNodeId.New(),
            new StudentId(Guid.Empty),
            "BCT101",
            "Integrals",
            parentNodeId: null,
            MasteryStatus.InProgress,
            notes: null,
            updatedAt: default);

        var exception = Assert.Throws<ArgumentException>(node.Launch);

        Assert.Equal("StudentId", exception.ParamName);
    }

    [Fact]
    public void MindMapNode_Update_ShouldTransitionMasteryStatusAndUpdateFields()
    {
        var initialTimestamp = DateTimeOffset.UtcNow.AddHours(-2);
        var node = new MindMapNode(
            MindMapNodeId.New(),
            StudentId.New(),
            "bct101",
            "Initial Concept",
            MindMapNodeId.New(),
            MasteryStatus.InProgress,
            "Initial notes",
            initialTimestamp);

        node.Update(
            "  mat202 ",
            "  Fundamental Theorem of Calculus  ",
            new MindMapNodeId(Guid.Empty),
            MasteryStatus.Gap,
            "  Needs more practice on definite integrals. ");

        Assert.Equal("MAT202", node.CourseCode);
        Assert.Equal("Fundamental Theorem of Calculus", node.ConceptTitle);
        Assert.Null(node.ParentNodeId);
        Assert.Equal(MasteryStatus.Gap, node.MasteryStatus);
        Assert.Equal("Needs more practice on definite integrals.", node.Notes);
        Assert.True(node.UpdatedAt > initialTimestamp);

        var newParentId = MindMapNodeId.New();
        node.Update(
            "MAT202",
            "Fundamental Theorem of Calculus",
            newParentId,
            MasteryStatus.Solid,
            "Mastered after P1 exercises.");

        Assert.Equal(newParentId, node.ParentNodeId);
        Assert.Equal(MasteryStatus.Solid, node.MasteryStatus);
        Assert.Equal("Mastered after P1 exercises.", node.Notes);
    }

    [Fact]
    public void MindMapNode_Update_ShouldThrowWhenMasteryStatusIsInvalid()
    {
        var node = new MindMapNode(
            MindMapNodeId.New(),
            StudentId.New(),
            "BCT101",
            "Limits",
            parentNodeId: null,
            MasteryStatus.InProgress,
            notes: null,
            updatedAt: default);

        Assert.Throws<ArgumentException>(() => node.Update(
            "BCT101",
            "Limits",
            parentNodeId: null,
            new MasteryStatus("INVALID"),
            notes: null));
    }

    [Theory]
    [InlineData("solid", "SOLID")]
    [InlineData(" in_progress ", "IN_PROGRESS")]
    [InlineData("GAP", "GAP")]
    public void MasteryStatusFrom_ShouldNormalizeValidCode(string input, string expected)
    {
        var status = MasteryStatus.From(input);

        Assert.Equal(expected, status.Code);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("MASTERED")]
    public void MasteryStatusFrom_ShouldThrowForInvalidCode(string invalidCode)
    {
        Assert.Throws<ArgumentException>(() => MasteryStatus.From(invalidCode));
    }

    [Fact]
    public void MindMapNodeId_ShouldRejectEmptyGuidAndParseValidGuid()
    {
        Assert.Throws<ArgumentException>(() => MindMapNodeId.From(Guid.Empty));
        Assert.False(MindMapNodeId.TryParse(Guid.Empty.ToString(), out _));
        Assert.False(MindMapNodeId.TryParse("not-a-guid", out _));

        var expected = Guid.NewGuid();
        Assert.True(MindMapNodeId.TryParse(expected.ToString(), out var parsed));
        Assert.Equal(expected, parsed.Value);
    }

    [Fact]
    public void MindMapNode_JsonSerialization_ShouldRoundTripValueObjectsAsScalars()
    {
        var node = new MindMapNode(
            MindMapNodeId.New(),
            StudentId.New(),
            "BCT101",
            "Vector Spaces",
            MindMapNodeId.New(),
            MasteryStatus.Solid,
            "Linear independence and basis.",
            DateTimeOffset.UtcNow);

        var json = JsonSerializer.Serialize(node, EntityOutputFormatter.JsonOptions);

        using var doc = JsonDocument.Parse(json);
        Assert.Equal(JsonValueKind.String, doc.RootElement.GetProperty("id").ValueKind);
        Assert.Equal(JsonValueKind.String, doc.RootElement.GetProperty("studentId").ValueKind);
        Assert.Equal(JsonValueKind.String, doc.RootElement.GetProperty("parentNodeId").ValueKind);
        Assert.Equal("SOLID", doc.RootElement.GetProperty("masteryStatus").GetString());

        var deserialized = JsonSerializer.Deserialize<MindMapNode>(json, EntityInputFormatter.JsonOptions);

        Assert.NotNull(deserialized);
        Assert.Equal(node.Id, deserialized.Id);
        Assert.Equal(node.StudentId, deserialized.StudentId);
        Assert.Equal(node.ParentNodeId, deserialized.ParentNodeId);
        Assert.Equal(MasteryStatus.Solid, deserialized.MasteryStatus);
    }

    [Fact]
    public void ExamReviewSession_ConstructorAndLaunch_ShouldNormalizeFieldsAndDefaultFocusConcepts()
    {
        var sessionId = ExamReviewSessionId.New();
        var studentId = StudentId.New();
        var targetDate = DateTimeOffset.UtcNow.AddDays(7);

        var session = new ExamReviewSession(
            sessionId,
            studentId,
            "  bcj0204  ",
            "  P1 Calculus Sprint  ",
            targetDate,
            focusConceptsJson: "   ",
            completed: false,
            createdAt: default,
            completedAt: null);

        session.Launch();

        Assert.Equal(sessionId, session.Id);
        Assert.Equal(studentId, session.StudentId);
        Assert.Equal("BCJ0204", session.CourseCode);
        Assert.Equal("P1 Calculus Sprint", session.Title);
        Assert.Equal(targetDate, session.TargetExamDate);
        Assert.Equal("[]", session.FocusConceptsJson);
        Assert.False(session.Completed);
        Assert.NotEqual(default, session.CreatedAt);
        Assert.Null(session.CompletedAt);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void ExamReviewSession_Constructor_ShouldThrowWhenCourseCodeIsInvalid(string invalidCourseCode)
    {
        var exception = Assert.Throws<ArgumentException>(() => new ExamReviewSession(
            ExamReviewSessionId.New(),
            StudentId.New(),
            invalidCourseCode,
            "P1 Review",
            DateTimeOffset.UtcNow.AddDays(3),
            focusConceptsJson: null,
            completed: false,
            createdAt: default,
            completedAt: null));

        Assert.Equal("courseCode", exception.ParamName);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void ExamReviewSession_Constructor_ShouldThrowWhenTitleIsInvalid(string invalidTitle)
    {
        var exception = Assert.Throws<ArgumentException>(() => new ExamReviewSession(
            ExamReviewSessionId.New(),
            StudentId.New(),
            "BCJ0204",
            invalidTitle,
            DateTimeOffset.UtcNow.AddDays(3),
            focusConceptsJson: null,
            completed: false,
            createdAt: default,
            completedAt: null));

        Assert.Equal("title", exception.ParamName);
    }

    [Fact]
    public void ExamReviewSession_Launch_ShouldThrowWhenIdOrStudentIdIsEmpty()
    {
        var missingIdSession = new ExamReviewSession(
            new ExamReviewSessionId(Guid.Empty),
            StudentId.New(),
            "BCJ0204",
            "P1 Review",
            DateTimeOffset.UtcNow.AddDays(3),
            focusConceptsJson: null,
            completed: false,
            createdAt: default,
            completedAt: null);

        var idException = Assert.Throws<ArgumentException>(missingIdSession.Launch);
        Assert.Equal("Id", idException.ParamName);

        var missingStudentSession = new ExamReviewSession(
            ExamReviewSessionId.New(),
            new StudentId(Guid.Empty),
            "BCJ0204",
            "P1 Review",
            DateTimeOffset.UtcNow.AddDays(3),
            focusConceptsJson: null,
            completed: false,
            createdAt: default,
            completedAt: null);

        var studentException = Assert.Throws<ArgumentException>(missingStudentSession.Launch);
        Assert.Equal("StudentId", studentException.ParamName);
    }

    [Fact]
    public void ExamReviewSession_MarkCompleted_ShouldSetCompletedAndPreserveOriginalTimestamp()
    {
        var session = new ExamReviewSession(
            ExamReviewSessionId.New(),
            StudentId.New(),
            "BCJ0204",
            "P2 Final Review",
            DateTimeOffset.UtcNow.AddDays(2),
            "[\"Limits\",\"Derivatives\"]",
            completed: false,
            createdAt: default,
            completedAt: null);

        session.MarkCompleted();

        Assert.True(session.Completed);
        Assert.NotNull(session.CompletedAt);

        var firstCompletedAt = session.CompletedAt;
        session.MarkCompleted();

        Assert.True(session.Completed);
        Assert.Equal(firstCompletedAt, session.CompletedAt);
    }

    [Fact]
    public void ExamReviewSessionId_ShouldRejectEmptyGuidAndParseValidGuid()
    {
        Assert.Throws<ArgumentException>(() => ExamReviewSessionId.From(Guid.Empty));
        Assert.False(ExamReviewSessionId.TryParse(Guid.Empty.ToString(), out _));
        Assert.False(ExamReviewSessionId.TryParse("invalid", out _));

        var expected = Guid.NewGuid();
        Assert.True(ExamReviewSessionId.TryParse(expected.ToString(), out var parsed));
        Assert.Equal(expected, parsed.Value);
    }

    [Fact]
    public void ExamReviewSession_JsonSerialization_ShouldRoundTripValueObjectsAsScalars()
    {
        var session = new ExamReviewSession(
            ExamReviewSessionId.New(),
            StudentId.New(),
            "BCJ0204",
            "P1 Exam Prep",
            DateTimeOffset.UtcNow.AddDays(5),
            "[\"Integrals\"]",
            completed: false,
            createdAt: DateTimeOffset.UtcNow,
            completedAt: null);

        var json = JsonSerializer.Serialize(session, EntityOutputFormatter.JsonOptions);

        using var doc = JsonDocument.Parse(json);
        Assert.Equal(JsonValueKind.String, doc.RootElement.GetProperty("id").ValueKind);
        Assert.Equal(JsonValueKind.String, doc.RootElement.GetProperty("studentId").ValueKind);
        Assert.Equal("BCJ0204", doc.RootElement.GetProperty("courseCode").GetString());

        var deserialized = JsonSerializer.Deserialize<ExamReviewSession>(json, EntityInputFormatter.JsonOptions);

        Assert.NotNull(deserialized);
        Assert.Equal(session.Id, deserialized.Id);
        Assert.Equal(session.StudentId, deserialized.StudentId);
        Assert.Equal("[\"Integrals\"]", deserialized.FocusConceptsJson);
    }
}
