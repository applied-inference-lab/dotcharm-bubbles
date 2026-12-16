using DotCharm.Bubbles.Internal;
using DotCharm.Bubbles.Timer;
using DotCharm.BubbleTea;

namespace DotCharm.Bubbles.Stopwatch;

public sealed record StopwatchTickMsg(int Id, int Tag) : IMsg;
public sealed record StopwatchStartStopMsg(int Id, bool Running) : IMsg;
public sealed record StopwatchResetMsg(int Id) : IMsg;

/// <summary>
/// Count-up stopwatch component.
/// </summary>
public sealed class StopwatchModel
{
    private TimeSpan _elapsed;
    private long _startTimestamp;
    private readonly int _id = IdGenerator.Next();
    private int _tag;
    private bool _running;

    public TimeSpan Interval { get; set; } = TimeSpan.FromSeconds(1);
    public int Id => _id;
    public bool Running => _running;

    public StopwatchModel(params Action<StopwatchModel>[] opts)
    {
        foreach (var opt in opts)
        {
            opt(this);
        }
    }

    public static StopwatchModel New(params Action<StopwatchModel>[] opts) => new(opts);

    public static Action<StopwatchModel> WithInterval(TimeSpan interval) => m => m.Interval = interval;

    public Cmd? Init() => Start();

    public Cmd? Start()
    {
        var id = _id;
        return Tea.Sequence(
            () => new StopwatchStartStopMsg(id, true),
            ScheduleTick(id, _tag, Interval));
    }

    public Cmd? Stop()
    {
        var id = _id;
        return () => new StopwatchStartStopMsg(id, false);
    }

    public Cmd? Toggle() => Running ? Stop() : Start();

    public Cmd? Reset()
    {
        var id = _id;
        return () => new StopwatchResetMsg(id);
    }

    public (StopwatchModel Model, Cmd? Command) Update(IMsg msg)
    {
        switch (msg)
        {
            case StopwatchStartStopMsg startStop:
                if (startStop.Id != _id)
                {
                    return (this, null);
                }
                if (startStop.Running && !_running)
                {
                    _startTimestamp = System.Diagnostics.Stopwatch.GetTimestamp();
                }
                if (!startStop.Running && _running)
                {
                    _elapsed += System.Diagnostics.Stopwatch.GetElapsedTime(_startTimestamp);
                }
                _running = startStop.Running;
                return (this, null);

            case StopwatchResetMsg reset:
                if (reset.Id != _id)
                {
                    return (this, null);
                }
                _elapsed = TimeSpan.Zero;
                _startTimestamp = System.Diagnostics.Stopwatch.GetTimestamp();
                return (this, null);

            case StopwatchTickMsg tick:
                if (!_running || tick.Id != _id)
                {
                    return (this, null);
                }
                if (tick.Tag > 0 && tick.Tag != _tag)
                {
                    return (this, null);
                }

                var now = System.Diagnostics.Stopwatch.GetTimestamp();
                _elapsed += System.Diagnostics.Stopwatch.GetElapsedTime(_startTimestamp, now);
                _startTimestamp = now;
                _tag++;
                return (this, ScheduleTick(_id, _tag, Interval));

            default:
                return (this, null);
        }
    }

    public TimeSpan Elapsed => _running
        ? _elapsed + System.Diagnostics.Stopwatch.GetElapsedTime(_startTimestamp)
        : _elapsed;

    public string View()
    {
        var interval = Interval > TimeSpan.Zero ? Interval : TimeSpan.FromSeconds(1);
        var elapsed = Elapsed;
        var truncated = TimeSpan.FromTicks(elapsed.Ticks - (elapsed.Ticks % interval.Ticks));
        return TimerModel.FormatGoDuration(truncated);
    }

    private static Cmd ScheduleTick(int id, int tag, TimeSpan interval) =>
        Tea.Tick(interval, _ => new StopwatchTickMsg(id, tag));
}
