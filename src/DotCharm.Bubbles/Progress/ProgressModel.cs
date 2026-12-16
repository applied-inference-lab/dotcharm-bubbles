using System.Globalization;
using System.Text;
using DotCharm.Bubbles.Internal;
using DotCharm.BubbleTea;
using DotCharm.Harmonica;
using DotCharm.Lipgloss;
using DotCharm.Lipgloss.Ansi;
using H = DotCharm.Harmonica.Harmonica;
using L = DotCharm.Lipgloss.Lipgloss;

namespace DotCharm.Bubbles.Progress;

public delegate ITerminalColor ColorFunc(double total, double current);

public sealed record ProgressFrameMsg(int Id, int Tag) : IMsg;

/// <summary>
/// Animated or static terminal progress bar with solid, CIELAB gradient, or dynamic color fills.
/// </summary>
public sealed class ProgressModel
{
    public const char DefaultFullCharHalfBlock = '▌';
    public const char DefaultFullCharFullBlock = '█';
    public const char DefaultEmptyCharBlock = '░';

    private const int Fps = 60;
    private const int DefaultWidth = 40;
    private const double DefaultFrequency = 18.0;
    private const double DefaultDamping = 1.0;

    private static readonly ITerminalColor DefaultBlendStart = L.Color("#5A56E0");
    private static readonly ITerminalColor DefaultBlendEnd = L.Color("#EE6FF8");
    private static readonly ITerminalColor DefaultFullColor = L.Color("#7571F9");
    private static readonly ITerminalColor DefaultEmptyColor = L.Color("#606060");

    private readonly int _id = IdGenerator.Next();
    private int _tag;
    private int _width = DefaultWidth;

    private Spring _spring;
    private bool _springCustomized;
    private double _percentShown;
    private double _targetPercent;
    private double _velocity;

    private ITerminalColor[]? _blend;
    private bool _scaleBlend;
    private ColorFunc? _colorFunc;

    public char Full { get; set; } = DefaultFullCharHalfBlock;
    public ITerminalColor FullColor { get; set; } = DefaultFullColor;
    public char Empty { get; set; } = DefaultEmptyCharBlock;
    public ITerminalColor EmptyColor { get; set; } = DefaultEmptyColor;

    public bool ShowPercentage { get; set; } = true;
    public string PercentFormat { get; set; } = "{0,3:0}%";
    public Style PercentageStyle { get; set; } = new();

    public int Width
    {
        get => _width;
        set => _width = value;
    }

    public double Percent => _targetPercent;
    public bool IsAnimating => !(Math.Abs(_percentShown - _targetPercent) < 0.001 && _velocity < 0.01);

    public ProgressModel(params Action<ProgressModel>[] opts)
    {
        foreach (var opt in opts)
        {
            opt(this);
        }

        if (!_springCustomized)
        {
            SetSpringOptions(DefaultFrequency, DefaultDamping);
        }
    }

    public static ProgressModel New(params Action<ProgressModel>[] opts) => new(opts);

    public static Action<ProgressModel> WithDefaultBlend() =>
        WithColors(DefaultBlendStart, DefaultBlendEnd);

    public static Action<ProgressModel> WithColors(params ITerminalColor[] colors)
    {
        if (colors.Length == 0)
        {
            return m =>
            {
                m.FullColor = DefaultFullColor;
                m._blend = null;
                m._colorFunc = null;
            };
        }

        if (colors.Length == 1)
        {
            var single = colors[0];
            return m =>
            {
                m.FullColor = single;
                m._colorFunc = null;
                m._blend = null;
            };
        }

        var stops = colors;
        return m => m._blend = stops;
    }

    public static Action<ProgressModel> WithColorFunc(ColorFunc fn) =>
        m =>
        {
            m._colorFunc = fn;
            m._blend = null;
        };

    public static Action<ProgressModel> WithFillCharacters(char full, char empty) =>
        m =>
        {
            m.Full = full;
            m.Empty = empty;
        };

    public static Action<ProgressModel> WithoutPercentage() =>
        m => m.ShowPercentage = false;

    public static Action<ProgressModel> WithWidth(int width) =>
        m => m.SetWidth(width);

    public static Action<ProgressModel> WithSpringOptions(double frequency, double damping) =>
        m =>
        {
            m.SetSpringOptions(frequency, damping);
            m._springCustomized = true;
        };

    public static Action<ProgressModel> WithScaled(bool enabled) =>
        m => m._scaleBlend = enabled;

    public Cmd? Init() => null;

    public (ProgressModel Model, Cmd? Command) Update(IMsg msg)
    {
        if (msg is not ProgressFrameMsg frame)
        {
            return (this, null);
        }

        if (frame.Id != _id || frame.Tag != _tag)
        {
            return (this, null);
        }

        if (!IsAnimating)
        {
            return (this, null);
        }

        (_percentShown, _velocity) = _spring.Update(_percentShown, _velocity, _targetPercent);
        return (this, NextFrame());
    }

    public void SetSpringOptions(double frequency, double damping) =>
        _spring = new Spring(H.Fps(Fps), frequency, damping);

    public void SetWidth(int width) => _width = width;

    public Cmd? SetPercent(double percent)
    {
        _targetPercent = ClampPercent(percent);
        _tag++;
        return NextFrame();
    }

    public Cmd? IncrPercent(double delta) => SetPercent(_targetPercent + delta);

    public Cmd? DecrPercent(double delta) => SetPercent(_targetPercent - delta);

    public string View() => ViewAs(_percentShown);

    public string ViewAs(double percent)
    {
        percent = ClampPercent(percent);
        var sb = new StringBuilder();
        var percentView = PercentageView(percent);
        BarView(sb, percent, AnsiEscape.StringWidth(percentView));
        sb.Append(percentView);
        return sb.ToString();
    }

    private Cmd NextFrame()
    {
        var done = new ProgressFrameMsg(_id, _tag);
        return Tea.Tick(TimeSpan.FromSeconds(1.0 / Fps), _ => done);
    }

    private void BarView(StringBuilder sb, double percent, int textWidth)
    {
        var tw = Math.Max(0, _width - textWidth);
        var fw = (int)Math.Round(tw * percent, MidpointRounding.AwayFromZero);
        fw = Math.Clamp(fw, 0, tw);

        var isHalfBlock = Full == DefaultFullCharHalfBlock;
        var fullStr = Full.ToString();

        if (_colorFunc is not null)
        {
            var halfBlockPerc = tw > 0 ? 0.5 / tw : 0.0;
            for (var i = 0; i < fw; i++)
            {
                var current = (double)i / tw;
                var style = new Style().Foreground(_colorFunc(percent, current));
                if (isHalfBlock)
                {
                    style = style.Background(_colorFunc(percent, Math.Min(current + halfBlockPerc, 1.0)));
                }
                sb.Append(style.Render(fullStr));
            }
        }
        else if (_blend is { Length: > 0 })
        {
            var multiplier = isHalfBlock ? 2 : 1;
            var steps = _scaleBlend ? fw * multiplier : tw * multiplier;
            var blend = steps > 0 ? L.Blend1D(steps, _blend) : [];

            var blendIndex = 0;
            for (var i = 0; i < fw; i++)
            {
                if (!isHalfBlock)
                {
                    if (i < blend.Length)
                    {
                        sb.Append(new Style().Foreground(blend[i]).Render(fullStr));
                    }
                    continue;
                }

                var fg = blendIndex < blend.Length ? blend[blendIndex] : FullColor;
                var bg = blendIndex + 1 < blend.Length ? blend[blendIndex + 1] : fg;
                sb.Append(new Style().Foreground(fg).Background(bg).Render(fullStr));
                blendIndex += 2;
            }
        }
        else if (fw > 0)
        {
            sb.Append(new Style().Foreground(FullColor).Render(new string(Full, fw)));
        }

        var emptyCount = Math.Max(0, tw - fw);
        if (emptyCount > 0)
        {
            sb.Append(new Style().Foreground(EmptyColor).Render(new string(Empty, emptyCount)));
        }
    }

    private string PercentageView(double percent)
    {
        if (!ShowPercentage)
        {
            return string.Empty;
        }

        var formatted = " " + string.Format(CultureInfo.InvariantCulture, PercentFormat, percent * 100.0);
        return PercentageStyle.Inline(true).Render(formatted);
    }

    private static double ClampPercent(double percent) =>
        double.IsNaN(percent) ? 0.0 : Math.Clamp(percent, 0.0, 1.0);
}
