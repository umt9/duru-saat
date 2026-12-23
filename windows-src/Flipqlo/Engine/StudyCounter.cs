using System;
using System.Diagnostics;

namespace Flipqlo.Engine;

// The UI samples the monotonic clock. A delayed frame never loses elapsed time.
internal sealed class StudyCounter
{
    internal const int MaxSeconds = 100 * 3600 - 1;
    private readonly Func<TimeSpan> _now;
    private TimeSpan _elapsed;
    private TimeSpan _startedAt;
    private int _duration;

    internal bool Running { get; private set; }
    internal bool Finished { get; private set; }
    internal bool Started { get; private set; }
    internal event Action? Completed;

    internal StudyCounter(int duration = 0, Func<TimeSpan>? now = null)
    {
        _now = now ?? (() => Stopwatch.GetElapsedTime(0));
        Reset(duration);
    }

    internal void Reset(int duration)
    {
        if (duration < 0 || duration > MaxSeconds) throw new ArgumentOutOfRangeException(nameof(duration));
        _duration = duration;
        _elapsed = TimeSpan.Zero;
        Started = Running = Finished = false;
    }

    internal void Start()
    {
        if (Running || Finished) return;
        _startedAt = _now();
        Started = Running = true;
    }

    internal void Pause()
    {
        if (!Running) return;
        _elapsed += _now() - _startedAt;
        Running = false;
        ReadSeconds();
    }

    internal int ReadSeconds()
    {
        var elapsed = Running ? _elapsed + (_now() - _startedAt) : _elapsed;
        int limit = _duration == 0 ? MaxSeconds : _duration;
        if (!Finished && elapsed.TotalSeconds >= limit)
        {
            _elapsed = TimeSpan.FromSeconds(limit);
            Running = false;
            Finished = true;
            Completed?.Invoke();
        }
        int whole = (int)Math.Min(limit, elapsed.Ticks / TimeSpan.TicksPerSecond);
        return _duration == 0 ? whole : _duration - whole;
    }
}
