using System.Collections.Concurrent;

namespace PublicaPlus.StudyNotebook.Service.Semantic.Preparation;

public sealed class CoursePreparationTracker
{
    private sealed class ProgressState
    {
        public string Status { get; set; } = "READY";
        public int CompletedTasks { get; set; }
        public int TotalTasks { get; set; }
        public string CurrentStep { get; set; } = "Concluído";
    }

    private readonly ConcurrentDictionary<string, ProgressState> _states = new(StringComparer.OrdinalIgnoreCase);

    private static string Key(Guid studentId, string courseCode) =>
        $"{studentId:N}:{courseCode.Trim().ToUpperInvariant()}";

    public bool TryStart(Guid studentId, string courseCode, int totalTasks)
    {
        var key = Key(studentId, courseCode);
        if (_states.TryGetValue(key, out var existing) &&
            (existing.Status == "PREPARING" || existing.Status == "READY"))
        {
            return false;
        }

        _states[key] = new ProgressState
        {
            Status = "PREPARING",
            CompletedTasks = 0,
            TotalTasks = Math.Max(1, totalTasks),
            CurrentStep = "Iniciando preparação com IA..."
        };

        return true;
    }

    public void Advance(Guid studentId, string courseCode, string currentStep)
    {
        var key = Key(studentId, courseCode);
        if (_states.TryGetValue(key, out var state))
        {
            state.CompletedTasks = Math.Min(state.TotalTasks, state.CompletedTasks + 1);
            state.CurrentStep = currentStep;
        }
    }

    public void Complete(Guid studentId, string courseCode)
    {
        var key = Key(studentId, courseCode);
        if (_states.TryGetValue(key, out var state))
        {
            state.CompletedTasks = state.TotalTasks;
            state.Status = "READY";
            state.CurrentStep = "Conteúdo pronto!";
        }
    }

    public void Fail(Guid studentId, string courseCode, string reason)
    {
        var key = Key(studentId, courseCode);
        if (_states.TryGetValue(key, out var state))
        {
            state.Status = "FAILED";
            state.CurrentStep = reason;
        }
    }

    public CoursePreparationStatus Get(Guid studentId, string courseCode)
    {
        var normalizedCode = courseCode.Trim().ToUpperInvariant();
        var key = Key(studentId, normalizedCode);
        if (!_states.TryGetValue(key, out var state))
        {
            return new CoursePreparationStatus(
                normalizedCode,
                "READY",
                0,
                0,
                100,
                "Pronto");
        }

        var percentage = state.TotalTasks > 0
            ? (int)Math.Round(state.CompletedTasks * 100.0 / state.TotalTasks)
            : 100;

        return new CoursePreparationStatus(
            normalizedCode,
            state.Status,
            state.CompletedTasks,
            state.TotalTasks,
            Math.Clamp(percentage, 0, 100),
            state.CurrentStep);
    }
}
