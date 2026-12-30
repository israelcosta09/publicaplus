using System.Text.Json;
using PublicaPlus.DegreePlanning.Service.Domain.Planning;
using PublicaPlus.SharedKernel.Domain.Identity;
using Xunit;

namespace PublicaPlus.DegreePlanning.Tests.Unit;

public sealed class AdjustmentHistoryEntryTests
{
    [Fact]
    public void Constructor_ValidReallocation_InitializesAllFieldsAndDefaults()
    {
        var planId = DegreePlanId.New();
        var studentId = StudentId.New();

        var entry = new AdjustmentHistoryEntry(
            new AdjustmentHistoryId(Guid.Empty),
            planId,
            studentId,
            "REALLOCATION",
            "FAILED",
            CourseCode.From("bcn0404-15"),
            "  Funcoes de Varias Variaveis  ",
            AcademicQuarter.From("2026.2"),
            AcademicQuarter.From("2026.3"),
            "Moved dependent course ESZ0002-17 from 2026.3 to 2027.1",
            "",
            default);

        Assert.NotEqual(Guid.Empty, entry.Id.Value);
        Assert.Equal(planId, entry.DegreePlanId);
        Assert.Equal(studentId, entry.StudentId);
        Assert.Equal("REALLOCATION", entry.ActionType);
        Assert.Equal("FAILED", entry.ReasonStatus);
        Assert.Equal("BCN0404-15", entry.CourseCode.Value);
        Assert.Equal("Funcoes de Varias Variaveis", entry.CourseName);
        Assert.Equal("2026.2", entry.OriginQuarter.Value);
        Assert.Equal("2026.3", entry.TargetQuarter.Value);
        Assert.Equal("Moved dependent course ESZ0002-17 from 2026.3 to 2027.1", entry.ChainDetails);
        Assert.Equal("{}", entry.UndoSnapshotJson);
        Assert.NotEqual(default, entry.CreatedAt);
    }

    [Fact]
    public void Constructor_ValidReversion_PreservesUndoSnapshotAndExplicitId()
    {
        var entryId = AdjustmentHistoryId.New();
        var planId = DegreePlanId.New();
        var studentId = StudentId.New();
        var timestamp = new DateTimeOffset(2026, 6, 15, 12, 0, 0, TimeSpan.Zero);
        var snapshot = JsonSerializer.Serialize(new { Quarter = "2026.2", Status = "PLANNED" });

        var entry = new AdjustmentHistoryEntry(
            entryId,
            planId,
            studentId,
            "REVERSION",
            "MANUAL_UNDO",
            CourseCode.From("BCN0404-15"),
            "Funcoes de Varias Variaveis",
            AcademicQuarter.From("2026.3"),
            AcademicQuarter.From("2026.2"),
            "Reverted chain reallocation",
            snapshot,
            timestamp);

        Assert.Equal(entryId, entry.Id);
        Assert.Equal("REVERSION", entry.ActionType);
        Assert.Equal(snapshot, entry.UndoSnapshotJson);
        Assert.Equal(timestamp, entry.CreatedAt);
    }

    [Theory]
    [InlineData("")]
    [InlineData("MOVE")]
    [InlineData("reallocation")]
    [InlineData("DELETE")]
    public void Constructor_InvalidActionType_ThrowsArgumentException(string invalidActionType)
    {
        Assert.Throws<ArgumentException>(() => new AdjustmentHistoryEntry(
            AdjustmentHistoryId.New(),
            DegreePlanId.New(),
            StudentId.New(),
            invalidActionType,
            "FAILED",
            CourseCode.From("BCN0404-15"),
            "Funcoes de Varias Variaveis",
            AcademicQuarter.From("2026.2"),
            AcademicQuarter.From("2026.3"),
            "Details",
            "{}",
            DateTimeOffset.UtcNow));
    }

    [Fact]
    public void ChainReallocation_WhenPrerequisiteFails_ShiftsPrerequisiteAndDependentsAcrossYearRollover()
    {
        var planId = DegreePlanId.New();
        var studentId = StudentId.New();
        var plan = new DegreePlan(
            planId,
            studentId,
            InterdisciplinaryDegree.Bct,
            "Engenharia Aeroespacial",
            AcademicQuarter.From("2026.2"),
            OnboardingMode.Manual,
            DateTimeOffset.UtcNow,
            null,
            []);

        // Chain: BCN0404-15 (2026.2) -> ESZ0002-17 (2026.3) -> ESZ0003-17 (2027.1)
        plan.AddCourse(CourseCode.From("BCN0404-15"), "Funcoes de Varias Variaveis", AcademicQuarter.From("2026.2"), CourseStatus.Failed, CourseGrade.F, CreditsTpei.From(4, 0, 0, 4));
        plan.AddCourse(CourseCode.From("ESZ0002-17"), "Aerodinamica I", AcademicQuarter.From("2026.3"), CourseStatus.Planned, null, CreditsTpei.From(4, 0, 0, 4));
        plan.AddCourse(CourseCode.From("ESZ0003-17"), "Aerodinamica II", AcademicQuarter.From("2027.1"), CourseStatus.Planned, null, CreditsTpei.From(4, 0, 0, 4));

        var failedPrereq = plan.Courses.Single(c => c.CourseCode.Value == "BCN0404-15");
        var dep1 = plan.Courses.Single(c => c.CourseCode.Value == "ESZ0002-17");
        var dep2 = plan.Courses.Single(c => c.CourseCode.Value == "ESZ0003-17");

        // Snapshot before reallocation
        var undoSnapshot = JsonSerializer.Serialize(plan.Courses.Select(c => new
        {
            Code = c.CourseCode.Value,
            Quarter = c.Quarter.Value,
            Status = c.Status.Value
        }));

        // Reallocate failed prerequisite to next quarter and push dependent chain forward
        var originQuarter = failedPrereq.Quarter;
        var retakeQuarter = originQuarter.Next(); // 2026.3
        plan.AddCourse(failedPrereq.CourseCode, failedPrereq.CourseName, retakeQuarter, CourseStatus.Planned, null, failedPrereq.Credits);

        if (dep1.Quarter.ToSortableNumber() <= retakeQuarter.ToSortableNumber())
        {
            dep1.Quarter = retakeQuarter.Next(); // 2027.1 (year rollover from 2026.3)
        }

        if (dep2.Quarter.ToSortableNumber() <= dep1.Quarter.ToSortableNumber())
        {
            dep2.Quarter = dep1.Quarter.Next(); // 2027.2
        }

        var historyEntry = new AdjustmentHistoryEntry(
            AdjustmentHistoryId.New(),
            planId,
            studentId,
            "REALLOCATION",
            "FAILED_PREREQUISITE",
            failedPrereq.CourseCode,
            failedPrereq.CourseName,
            originQuarter,
            retakeQuarter,
            "ESZ0002-17: 2026.3 -> 2027.1; ESZ0003-17: 2027.1 -> 2027.2",
            undoSnapshot,
            DateTimeOffset.UtcNow);

        Assert.Equal("2026.3", retakeQuarter.Value);
        Assert.Equal("2027.1", dep1.Quarter.Value);
        Assert.Equal("2027.2", dep2.Quarter.Value);
        Assert.True(dep1.Quarter.ToSortableNumber() > retakeQuarter.ToSortableNumber());
        Assert.True(dep2.Quarter.ToSortableNumber() > dep1.Quarter.ToSortableNumber());

        Assert.Equal("REALLOCATION", historyEntry.ActionType);
        Assert.Equal("2026.2", historyEntry.OriginQuarter.Value);
        Assert.Equal("2026.3", historyEntry.TargetQuarter.Value);
        Assert.Contains("ESZ0002-17", historyEntry.ChainDetails);
        Assert.Contains("ESZ0003-17", historyEntry.ChainDetails);
        Assert.Contains("BCN0404-15", historyEntry.UndoSnapshotJson);
    }

    [Fact]
    public void AcademicQuarter_NextAndToSortableNumber_HandlesYearRolloverCorrectly()
    {
        var q1 = AcademicQuarter.From("2026.1");
        var q2 = q1.Next();
        var q3 = q2.Next();
        var nextYearQ1 = q3.Next();

        Assert.Equal("2026.2", q2.Value);
        Assert.Equal("2026.3", q3.Value);
        Assert.Equal("2027.1", nextYearQ1.Value);

        Assert.True(q1.ToSortableNumber() < q2.ToSortableNumber());
        Assert.True(q2.ToSortableNumber() < q3.ToSortableNumber());
        Assert.True(q3.ToSortableNumber() < nextYearQ1.ToSortableNumber());
    }
}
