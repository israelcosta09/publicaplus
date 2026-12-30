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

        Broadcast(studentId, courseCode);
        return true;
    }

    public void Advance(Guid studentId, string courseCode, string currentStep)
    {
        var key = Key(studentId, courseCode);
        if (_states.TryGetValue(key, out var state))
        {
            state.CompletedTasks = Math.Min(state.TotalTasks, state.CompletedTasks + 1);
            state.CurrentStep = currentStep;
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
