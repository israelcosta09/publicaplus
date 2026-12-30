using System.Text.Json.Serialization;
using PublicaPlus.SharedKernel.Domain.Attributes;
using PublicaPlus.SharedKernel.Domain.Identity;

namespace PublicaPlus.DegreePlanning.Service.Domain.Planning;

[Entity]
public sealed class AdjustmentHistoryEntry
{
    public AdjustmentHistoryId Id { get; set; }

    public DegreePlanId DegreePlanId { get; set; }

    public StudentId StudentId { get; set; }

    public string ActionType { get; set; } = string.Empty;

    public string ReasonStatus { get; set; } = string.Empty;

    public CourseCode CourseCode { get; set; }

    public string CourseName { get; set; } = string.Empty;

    public AcademicQuarter OriginQuarter { get; set; }

    public AcademicQuarter TargetQuarter { get; set; }

    public string ChainDetails { get; set; } = string.Empty;

    public string UndoSnapshotJson { get; set; } = "{}";

    public DateTimeOffset CreatedAt { get; set; }

    private AdjustmentHistoryEntry()
    {
    }

    [JsonConstructor]
    public AdjustmentHistoryEntry(
        AdjustmentHistoryId id,
        DegreePlanId degreePlanId,
        StudentId studentId,
        string actionType,
        string reasonStatus,
        CourseCode courseCode,
        string courseName,
        AcademicQuarter originQuarter,
        AcademicQuarter targetQuarter,
        string chainDetails,
        string undoSnapshotJson,
        DateTimeOffset createdAt)
    {
        if (actionType is not ("REALLOCATION" or "REVERSION"))
        {
            throw new ArgumentException(
                $"Invalid action type '{actionType}'. Allowed values: REALLOCATION, REVERSION.",
                nameof(actionType));
        }

        Id = id.Value == Guid.Empty ? AdjustmentHistoryId.New() : id;
        DegreePlanId = degreePlanId;
        StudentId = studentId;
        ActionType = actionType;
        ReasonStatus = reasonStatus;
        CourseCode = CourseCode.From(courseCode.Value);
        CourseName = courseName.Trim();
        OriginQuarter = AcademicQuarter.From(originQuarter.Value);
        TargetQuarter = AcademicQuarter.From(targetQuarter.Value);
        ChainDetails = chainDetails;
        UndoSnapshotJson = string.IsNullOrWhiteSpace(undoSnapshotJson) ? "{}" : undoSnapshotJson;
        CreatedAt = createdAt == default ? DateTimeOffset.UtcNow : createdAt;
    }
}
