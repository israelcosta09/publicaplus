using System.Collections.Concurrent;
using System.Threading.Channels;

namespace PublicaPlus.StudyNotebook.Service.Semantic.Preparation;

public sealed class CoursePreparationTracker
{
    private sealed class ProgressState
    {
        public string Status { get; set; } = "READY";
        public int CompletedTasks { get; set; }
        public int TotalTasks { get; set; }
        public string CurrentStep { get; set; } = "Concluído";
        public List<CoursePreparationStep> Steps { get; set; } = [];
    }

    private readonly ConcurrentDictionary<string, ProgressState> _states = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<string, ConcurrentDictionary<Guid, Channel<CoursePreparationStatus>>> _subscribers = new(StringComparer.OrdinalIgnoreCase);

    private static string Key(Guid studentId, string courseCode) =>
        $"{studentId:N}:{courseCode.Trim().ToUpperInvariant()}";

    public (Guid SubscriptionId, ChannelReader<CoursePreparationStatus> Reader) Subscribe(Guid studentId, string courseCode)
    {
        var key = Key(studentId, courseCode);
        var subId = Guid.NewGuid();
        var channel = Channel.CreateUnbounded<CoursePreparationStatus>();
        var bucket = _subscribers.GetOrAdd(key, _ => new ConcurrentDictionary<Guid, Channel<CoursePreparationStatus>>());
        bucket[subId] = channel;
        return (subId, channel.Reader);
    }

    public void Unsubscribe(Guid studentId, string courseCode, Guid subscriptionId)
    {
        var key = Key(studentId, courseCode);
        if (_subscribers.TryGetValue(key, out var bucket) && bucket.TryRemove(subscriptionId, out var channel))
        {
            channel.Writer.TryComplete();
        }
    }

    private void Broadcast(Guid studentId, string courseCode)
    {
        var key = Key(studentId, courseCode);
        if (_subscribers.TryGetValue(key, out var bucket) && !bucket.IsEmpty)
        {
            var snapshot = Get(studentId, courseCode);
            foreach (var ch in bucket.Values)
            {
                ch.Writer.TryWrite(snapshot);
            }
        }
    }

    public void ResetAll(Guid studentId)
    {
        var prefix = $"{studentId:N}:";
        foreach (var key in _states.Keys.Where(k => k.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)).ToList())
        {
            _states.TryRemove(key, out _);
        }
    }

    public void ResetCourse(Guid studentId, string courseCode)
    {
        var key = Key(studentId, courseCode);
        _states.TryRemove(key, out _);
    }

    public bool TryStart(Guid studentId, string courseCode, int totalTasks, IReadOnlyList<string>? stepLabels = null)
    {
        var key = Key(studentId, courseCode);
        if (_states.TryGetValue(key, out var existing) &&
            (existing.Status == "PREPARING" || existing.Status == "READY"))
        {
            return false;
        }

        var steps = (stepLabels ?? [])
            .Select((label, idx) => new CoursePreparationStep(label, idx == 0 ? "IN_PROGRESS" : "PENDING"))
            .ToList();

        _states[key] = new ProgressState
        {
            Status = "PREPARING",
            CompletedTasks = 0,
            TotalTasks = Math.Max(1, steps.Count > 0 ? steps.Count : totalTasks),
            CurrentStep = steps.Count > 0 ? steps[0].Label : "Iniciando preparação com IA...",
            Steps = steps
        };

        Broadcast(studentId, courseCode);
        return true;
    }

    public void SetSteps(Guid studentId, string courseCode, IReadOnlyList<string> stepLabels)
    {
        if (stepLabels.Count == 0) return;
        var key = Key(studentId, courseCode);
        var state = _states.GetOrAdd(key, _ => new ProgressState { Status = "PREPARING" });
        state.Status = "PREPARING";
        state.TotalTasks = stepLabels.Count;
        state.CompletedTasks = 0;
        state.Steps = stepLabels
            .Select((label, idx) => new CoursePreparationStep(label, idx == 0 ? "IN_PROGRESS" : "PENDING"))
            .ToList();
        state.CurrentStep = stepLabels[0];
        Broadcast(studentId, courseCode);
    }

    public void Advance(Guid studentId, string courseCode, string currentStep)
    {
        var key = Key(studentId, courseCode);
        if (_states.TryGetValue(key, out var state))
        {
            var finishedIdx = state.CompletedTasks;
            state.CompletedTasks = Math.Min(state.TotalTasks, state.CompletedTasks + 1);
            if (finishedIdx >= 0 && finishedIdx < state.Steps.Count)
            {
                state.Steps[finishedIdx] = state.Steps[finishedIdx] with { Status = "DONE" };
            }
            if (state.CompletedTasks < state.Steps.Count)
            {
                state.Steps[state.CompletedTasks] = state.Steps[state.CompletedTasks] with { Status = "IN_PROGRESS" };
                state.CurrentStep = state.Steps[state.CompletedTasks].Label;
            }
            else
            {
                state.CurrentStep = currentStep;
            }
            Broadcast(studentId, courseCode);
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
            state.Steps = state.Steps.Select(s => s with { Status = "DONE" }).ToList();
            Broadcast(studentId, courseCode);
        }
    }

    public void Fail(Guid studentId, string courseCode, string reason)
    {
        var key = Key(studentId, courseCode);
        if (_states.TryGetValue(key, out var state))
        {
            state.Status = "FAILED";
            state.CurrentStep = reason;
            Broadcast(studentId, courseCode);
        }
    }

    public CoursePreparationStatus Get(Guid studentId, string courseCode, bool hasExistingContent = false)
    {
        var normalizedCode = courseCode.Trim().ToUpperInvariant();
        var key = Key(studentId, normalizedCode);
        if (!_states.TryGetValue(key, out var state))
        {
            if (hasExistingContent)
            {
                return new CoursePreparationStatus(
                    normalizedCode,
                    "READY",
                    0,
                    0,
                    100,
                    "Pronto",
                    []);
            }

            return new CoursePreparationStatus(
                normalizedCode,
                "NOT_STARTED",
                0,
                0,
                0,
                "Aguardando início da preparação...",
                []);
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
            state.CurrentStep,
            state.Steps.ToList());
    }
}
