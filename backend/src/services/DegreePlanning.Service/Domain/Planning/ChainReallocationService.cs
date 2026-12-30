using System.Text.Json;

namespace PublicaPlus.DegreePlanning.Service.Domain.Planning;

public sealed class ChainReallocationService
{
    public const int MaxCreditsPerQuarter = 24;
    public const int MaxCascadeDepth = 12;

    public AdjustmentHistoryEntry? ApplyIfNeeded(
        DegreePlan plan,
        PlannedCourse updatedCourse,
        CourseStatus previousStatus,
        CourseGrade? previousGrade)
    {
        if (updatedCourse.Status != CourseStatus.Failed && updatedCourse.Status != CourseStatus.Cancelled)
        {
            return null;
        }

        var snapshotJson = JsonSerializer.Serialize(
            plan.Courses.Select(c => new
            {
                Id = c.Id.Value,
                CourseCode = c.CourseCode.Value,
                c.CourseName,
                Quarter = c.Quarter.Value,
                Status = c.Status.Value,
                Grade = c.Grade?.Value,
                c.Credits.Theory,
                c.Credits.Practice,
                c.Credits.Extension,
                c.Credits.Individual,
                PreviousStatus = c.Id == updatedCourse.Id ? previousStatus.Value : c.Status.Value,
                PreviousGrade = c.Id == updatedCourse.Id ? previousGrade?.Value : c.Grade?.Value
            }));

        var originQuarter = updatedCourse.Quarter;
        var targetQuarter = originQuarter.Next();
        var chainSteps = new List<string>();

        var alreadyScheduledRetake = plan.Courses.Any(c =>
            c.Id != updatedCourse.Id
            && string.Equals(c.CourseCode.Value, updatedCourse.CourseCode.Value, StringComparison.OrdinalIgnoreCase)
            && c.Status == CourseStatus.Planned
            && c.Quarter.ToSortableNumber() >= targetQuarter.ToSortableNumber());

        if (!alreadyScheduledRetake)
        {
            plan.AddCourse(
                updatedCourse.CourseCode,
                updatedCourse.CourseName,
                targetQuarter,
                CourseStatus.Planned,
                null,
                updatedCourse.Credits);

            chainSteps.Add($"{updatedCourse.CourseCode.Value} realocada de {originQuarter.Value} para {targetQuarter.Value}");
        }

        var currentQuarter = targetQuarter;
        for (var depth = 0; depth < MaxCascadeDepth; depth++)
        {
            var plannedInQuarter = plan.Courses
                .Where(c => c.Status == CourseStatus.Planned && c.Quarter == currentQuarter)
                .ToList();

            var quarterCredits = plannedInQuarter.Sum(c => c.Credits.CpCredits);
            if (quarterCredits <= MaxCreditsPerQuarter || plannedInQuarter.Count <= 1)
            {
                break;
            }

            var courseToShift = plannedInQuarter
                .LastOrDefault(c => !string.Equals(c.CourseCode.Value, updatedCourse.CourseCode.Value, StringComparison.OrdinalIgnoreCase))
                ?? plannedInQuarter[^1];

            var nextQuarter = currentQuarter.Next();
            courseToShift.MoveToQuarter(nextQuarter);
            chainSteps.Add($"{courseToShift.CourseCode.Value} deslocada em cadeia de {currentQuarter.Value} para {nextQuarter.Value}");

            currentQuarter = nextQuarter;
        }

        var chainDetails = chainSteps.Count > 0
            ? string.Join("; ", chainSteps)
            : $"{updatedCourse.CourseCode.Value} marcada como {updatedCourse.Status.Value} em {originQuarter.Value}";

        return new AdjustmentHistoryEntry(
            AdjustmentHistoryId.New(),
            plan.Id,
            plan.StudentId,
            "REALLOCATION",
            updatedCourse.Status.Value,
            updatedCourse.CourseCode,
            updatedCourse.CourseName,
            originQuarter,
            targetQuarter,
            chainDetails,
            snapshotJson,
            DateTimeOffset.UtcNow);
    }

    public AdjustmentHistoryEntry Revert(DegreePlan plan, AdjustmentHistoryEntry originalEntry)
    {
        using var document = JsonDocument.Parse(originalEntry.UndoSnapshotJson);
        if (document.RootElement.ValueKind == JsonValueKind.Array)
        {
            var restoredCourses = new List<PlannedCourse>();
            foreach (var item in document.RootElement.EnumerateArray())
            {
                var id = item.TryGetProperty("Id", out var idProp) && Guid.TryParse(idProp.GetString(), out var parsedId)
                    ? PlannedCourseId.From(parsedId)
                    : PlannedCourseId.New();

                var courseCode = CourseCode.From(item.GetProperty("CourseCode").GetString() ?? "UNKNOWN");
                var courseName = item.GetProperty("CourseName").GetString() ?? "Course";
                var quarter = AcademicQuarter.From(item.GetProperty("Quarter").GetString() ?? plan.CurrentQuarter.Value);
                var statusRaw = item.TryGetProperty("PreviousStatus", out var prevStatusProp)
                    ? prevStatusProp.GetString()
                    : item.GetProperty("Status").GetString();
                var status = CourseStatus.From(statusRaw ?? "PLANNED");

                string? gradeRaw = null;
                if (item.TryGetProperty("PreviousGrade", out var prevGradeProp))
                {
                    gradeRaw = prevGradeProp.ValueKind == JsonValueKind.String
                        ? prevGradeProp.GetString()
                        : null;
                }
                else if (item.TryGetProperty("Grade", out var gradeProp) && gradeProp.ValueKind == JsonValueKind.String)
                {
                    gradeRaw = gradeProp.GetString();
                }

                CourseGrade? grade = string.IsNullOrWhiteSpace(gradeRaw) ? null : CourseGrade.From(gradeRaw);

                var credits = CreditsTpei.From(
                    item.GetProperty("Theory").GetInt32(),
                    item.GetProperty("Practice").GetInt32(),
                    item.GetProperty("Extension").GetInt32(),
                    item.GetProperty("Individual").GetInt32());

                restoredCourses.Add(new PlannedCourse(
                    id,
                    plan.Id,
                    plan.StudentId,
                    courseCode,
                    courseName,
                    quarter,
                    status,
                    grade,
                    credits));
            }

            plan.ReplaceCourses(restoredCourses);
        }

        return new AdjustmentHistoryEntry(
            AdjustmentHistoryId.New(),
            plan.Id,
            plan.StudentId,
            "REVERSION",
            originalEntry.ReasonStatus,
            originalEntry.CourseCode,
            originalEntry.CourseName,
            originalEntry.TargetQuarter,
            originalEntry.OriginQuarter,
            $"Reversão do ajuste '{originalEntry.ChainDetails}'",
            "{}",
            DateTimeOffset.UtcNow);
    }
}
