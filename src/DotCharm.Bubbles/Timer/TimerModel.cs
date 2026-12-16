using System.Globalization;
using System.Text;
using DotCharm.Bubbles.Internal;
using DotCharm.BubbleTea;

namespace DotCharm.Bubbles.Timer;

public sealed record TimerStartStopMsg(int Id, bool Running) : IMsg;
public sealed record TimerTickMsg(int Id, int Tag, bool Timeout) : IMsg;
public sealed record TimerTimeoutMsg(int Id) : IMsg;

/// <summary>
/// Countdown timer component.
/// </summary>
public sealed class TimerModel
{
    private readonly int _id = IdGenerator.Next();
    private int _tag;
    private bool _running = true;

    public TimeSpan Timeout { get; set; }
    public TimeSpan Interval { get; set; } = TimeSpan.FromSeconds(1);
    public int Id => _id;

    public TimerModel(TimeSpan timeout, params Action<TimerModel>[] opts)
    {
        Timeout = timeout;
        foreach (var opt in opts)
        {
            opt(this);
        }
    }

    public static TimerModel New(TimeSpan timeout, params Action<TimerModel>[] opts) => new(timeout, opts);

    public static Action<TimerModel> WithInterval(TimeSpan interval) => m => m.Interval = interval;

    public bool Running => !TimedOut && _running;

    public bool TimedOut => Timeout <= TimeSpan.Zero;

    public Cmd? Init() => ScheduleTick();

    public (TimerModel Model, Cmd? Command) Update(IMsg msg)
    {
        switch (msg)
        {
            case TimerStartStopMsg startStop:
                if (startStop.Id != 0 && startStop.Id != _id)
                {
                    return (this, null);
                }
                if (_running == startStop.Running)
                {
                    return (this, null);
                }
                _running = startStop.Running;
                return _running ? (this, ScheduleTick()) : (this, null);

            case TimerTickMsg tick:
                if (!Running || (tick.Id != 0 && tick.Id != _id))
                {
                    return (this, null);
                }
                if (tick.Tag > 0 && tick.Tag != _tag)
                {
                    return (this, null);
                }

                Timeout -= Interval;
                _tag++;
                return (this, Tea.Batch(ScheduleTick(), EmitTimeout()));

            default:
                return (this, null);
        }
    }

    public string View() => FormatGoDuration(Timeout);

    public Cmd? Start() => StartStop(true);
    public Cmd? Stop() => StartStop(false);
    public Cmd? Toggle() => StartStop(!Running);

    private Cmd ScheduleTick()
    {
        var id = _id;
        var tag = _tag;
        var timedOut = TimedOut;
        return Tea.Tick(Interval, _ => new TimerTickMsg(id, tag, timedOut));
    }

    private Cmd? EmitTimeout()
    {
        if (!TimedOut)
        {
            return null;
        }
        var id = _id;
        return () => new TimerTimeoutMsg(id);
    }

    private Cmd? StartStop(bool running)
    {
        if (running && TimedOut)
        {
            return null;
        }
        var id = _id;
        return () => new TimerStartStopMsg(id, running);
    }

    internal static string FormatGoDuration(TimeSpan d)
    {
        if (d == TimeSpan.Zero)
        {
            return "0s";
        }

        var sb = new StringBuilder();
        if (d < TimeSpan.Zero)
        {
            sb.Append('-');
            d = d.Negate();
        }

        if (d >= TimeSpan.FromSeconds(1))
        {
            var totalHours = (long)d.TotalHours;
            if (totalHours > 0)
            {
                sb.Append(totalHours).Append('h');
            }
            if (totalHours > 0 || d.Minutes > 0)
            {
                sb.Append(d.Minutes).Append('m');
            }
            var sec = d.Seconds + (d.Ticks % TimeSpan.TicksPerSecond) / (double)TimeSpan.TicksPerSecond;
            sb.Append(sec.ToString("0.#########", CultureInfo.InvariantCulture)).Append('s');
            return sb.ToString();
        }

        if (d >= TimeSpan.FromMilliseconds(1))
        {
            sb.Append(d.TotalMilliseconds.ToString("0.######", CultureInfo.InvariantCulture)).Append("ms");
            return sb.ToString();
        }

        sb.Append((d.TotalMilliseconds * 1000.0).ToString("0.###", CultureInfo.InvariantCulture)).Append("µs");
        return sb.ToString();
    }
}
