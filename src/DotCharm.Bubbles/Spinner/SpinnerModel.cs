using DotCharm.Bubbles.Internal;
using DotCharm.BubbleTea;
using DotCharm.Lipgloss;

namespace DotCharm.Bubbles.Spinner;

/// <summary>
/// A set of frames and frame duration used to animate a spinner.
/// </summary>
public sealed record Spinner(IReadOnlyList<string> Frames, TimeSpan Fps);

/// <summary>
/// Built-in spinner presets matching Charmbracelet's Bubbles v2.
/// </summary>
public static class Spinners
{
    public static readonly Spinner Line = new(["|", "/", "-", "\\"], TimeSpan.FromSeconds(1) / 10);
    public static readonly Spinner Dot = new(["⣾ ", "⣽ ", "⣻ ", "⢿ ", "⡿ ", "⣟ ", "⣯ ", "⣷ "], TimeSpan.FromSeconds(1) / 10);
    public static readonly Spinner MiniDot = new(["⠋", "⠙", "⠹", "⠸", "⠼", "⠴", "⠦", "⠧", "⠇", "⠏"], TimeSpan.FromSeconds(1) / 12);
    public static readonly Spinner Jump = new(["⢄", "⢂", "⢁", "⡁", "⡈", "⡐", "⡠"], TimeSpan.FromSeconds(1) / 10);
    public static readonly Spinner Pulse = new(["█", "▓", "▒", "░"], TimeSpan.FromSeconds(1) / 8);
    public static readonly Spinner Points = new(["∙∙∙", "●∙∙", "∙●∙", "∙∙●"], TimeSpan.FromSeconds(1) / 7);
    public static readonly Spinner Globe = new(["🌍", "🌎", "🌏"], TimeSpan.FromSeconds(1) / 4);
    public static readonly Spinner Moon = new(["🌑", "🌒", "🌓", "🌔", "🌕", "🌖", "🌗", "🌘"], TimeSpan.FromSeconds(1) / 8);
    public static readonly Spinner Monkey = new(["🙈", "🙉", "🙊"], TimeSpan.FromSeconds(1) / 3);
    public static readonly Spinner Meter = new(["▱▱▱", "▰▱▱", "▰▰▱", "▰▰▰", "▰▰▱", "▰▱▱", "▱▱▱"], TimeSpan.FromSeconds(1) / 7);
    public static readonly Spinner Hamburger = new(["☱", "☲", "☴", "☲"], TimeSpan.FromSeconds(1) / 3);
    public static readonly Spinner Ellipsis = new(["", ".", "..", "..."], TimeSpan.FromSeconds(1) / 3);
}

public sealed record SpinnerTickMsg(DateTimeOffset Time, int Id, int Tag) : IMsg;

/// <summary>
/// Animated terminal spinner component.
/// </summary>
public sealed class SpinnerModel
{
    private int _frame;
    private readonly int _id = IdGenerator.Next();
    private int _tag;

    public Spinner Spinner { get; set; } = Spinners.Line;
    public Style Style { get; set; } = new();

    public int Id => _id;

    public SpinnerModel() { }

    public SpinnerModel(params Action<SpinnerModel>[] opts)
    {
        foreach (var opt in opts)
        {
            opt(this);
        }
    }

    public static SpinnerModel New(params Action<SpinnerModel>[] opts) => new(opts);

    public static Action<SpinnerModel> WithSpinner(Spinner spinner) => m => m.Spinner = spinner;
    public static Action<SpinnerModel> WithStyle(Style style) => m => m.Style = style;

    public (SpinnerModel Model, Cmd? Command) Update(IMsg msg)
    {
        if (msg is not SpinnerTickMsg tick)
        {
            return (this, null);
        }

        if (tick.Id > 0 && tick.Id != _id)
        {
            return (this, null);
        }

        if (tick.Tag > 0 && tick.Tag != _tag)
        {
            return (this, null);
        }

        _frame++;
        if (_frame >= Spinner.Frames.Count)
        {
            _frame = 0;
        }

        _tag++;
        return (this, ScheduleTick(_id, _tag));
    }

    public string View()
    {
        if (_frame >= Spinner.Frames.Count)
        {
            return "(error)";
        }

        return Style.Render(Spinner.Frames[_frame]);
    }

    public IMsg Tick() => new SpinnerTickMsg(DateTimeOffset.Now, _id, _tag);

    private Cmd ScheduleTick(int id, int tag) =>
        Tea.Tick(Spinner.Fps, t => new SpinnerTickMsg(t, id, tag));
}
