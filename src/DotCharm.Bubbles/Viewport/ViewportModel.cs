using System.Text;
using DotCharm.Bubbles.Internal;
using DotCharm.Bubbles.Key;
using DotCharm.BubbleTea;
using DotCharm.Lipgloss;
using DotCharm.Lipgloss.Ansi;
using L = DotCharm.Lipgloss.Lipgloss;

namespace DotCharm.Bubbles.Viewport;

public readonly record struct GutterContext(int Index, int TotalLines, bool Soft);

public delegate string GutterFunc(GutterContext context);

public sealed class ViewportKeyMap
{
    public KeyBinding PageDown { get; set; } = new(KeyBinding.WithKeys("pgdown", "space", "f"), KeyBinding.WithHelp("f/pgdn", "page down"));
    public KeyBinding PageUp { get; set; } = new(KeyBinding.WithKeys("pgup", "b"), KeyBinding.WithHelp("b/pgup", "page up"));
    public KeyBinding HalfPageUp { get; set; } = new(KeyBinding.WithKeys("u", "ctrl+u"), KeyBinding.WithHelp("u", "½ page up"));
    public KeyBinding HalfPageDown { get; set; } = new(KeyBinding.WithKeys("d", "ctrl+d"), KeyBinding.WithHelp("d", "½ page down"));
    public KeyBinding Up { get; set; } = new(KeyBinding.WithKeys("up", "k"), KeyBinding.WithHelp("↑/k", "up"));
    public KeyBinding Down { get; set; } = new(KeyBinding.WithKeys("down", "j"), KeyBinding.WithHelp("↓/j", "down"));
    public KeyBinding Left { get; set; } = new(KeyBinding.WithKeys("left", "h"), KeyBinding.WithHelp("←/h", "move left"));
    public KeyBinding Right { get; set; } = new(KeyBinding.WithKeys("right", "l"), KeyBinding.WithHelp("→/l", "move right"));

    public static ViewportKeyMap DefaultKeyMap() => new();
}

/// <summary>
/// Scrollable viewport component supporting soft-wrapping, horizontal scrolling,
/// left gutters, per-line styling, search highlights, and mouse wheel events.
/// </summary>
public sealed class ViewportModel
{
    private const int DefaultHorizontalStep = 6;

    private int _width;
    private int _height;
    private int _yOffset;
    private int _xOffset;
    private int _horizontalStep = DefaultHorizontalStep;
    private string[] _lines = [];
    private int _longestLineWidth;

    public ViewportKeyMap KeyMap { get; set; } = ViewportKeyMap.DefaultKeyMap();
    public bool SoftWrap { get; set; }
    public bool FillHeight { get; set; }
    public bool MouseWheelEnabled { get; set; } = true;
    public int MouseWheelDelta { get; set; } = 3;
    public int YPosition { get; set; }
    public Style Style { get; set; } = new();
    public GutterFunc? LeftGutterFunc { get; set; }
    public Style HighlightStyle { get; set; } = new();
    public Style SelectedHighlightStyle { get; set; } = new();
    public Func<int, Style>? StyleLineFunc { get; set; }

    public int Width
    {
        get => _width;
        set => _width = value;
    }

    public int Height
    {
        get => _height;
        set => _height = value;
    }

    public int YOffset => _yOffset;
    public int XOffset => _xOffset;

    public ViewportModel(params Action<ViewportModel>[] opts)
    {
        foreach (var opt in opts)
        {
            opt(this);
        }
    }

    public static ViewportModel New(params Action<ViewportModel>[] opts) => new(opts);

    public static Action<ViewportModel> WithWidth(int width) => m => m._width = width;
    public static Action<ViewportModel> WithHeight(int height) => m => m._height = height;

    public Cmd? Init() => null;

    public void SetWidth(int width) => _width = width;
    public void SetHeight(int height) => _height = height;
    public void SetHorizontalStep(int n) => _horizontalStep = Math.Max(0, n);

    public bool AtTop => _yOffset <= 0;
    public bool AtBottom => _yOffset >= MaxYOffset();
    public bool PastBottom => _yOffset > MaxYOffset();

    public double ScrollPercent()
    {
        var maxY = MaxYOffset();
        if (maxY == 0)
        {
            return 1.0;
        }
        return Math.Clamp((double)_yOffset / maxY, 0.0, 1.0);
    }

    public double HorizontalScrollPercent()
    {
        if (_xOffset >= _longestLineWidth - _width)
        {
            return 1.0;
        }
        var denom = (double)_longestLineWidth - _width;
        if (denom <= 0)
        {
            return 1.0;
        }
        return Math.Clamp(_xOffset / denom, 0.0, 1.0);
    }

    public void SetContent(string content)
    {
        var normalized = content.Replace("\r\n", "\n", StringComparison.Ordinal);
        SetContentLines(normalized.Split('\n'));
    }

    public void SetContentLines(IReadOnlyList<string> lines)
    {
        if (lines.Count == 0 || (lines.Count == 1 && AnsiEscape.StringWidth(lines[0]) == 0))
        {
            _lines = [];
        }
        else
        {
            var expanded = new List<string>(lines.Count);
            foreach (var line in lines)
            {
                var norm = line.Replace("\r\n", "\n", StringComparison.Ordinal);
                if (norm.Contains('\n', StringComparison.Ordinal))
                {
                    expanded.AddRange(norm.Split('\n'));
                }
                else
                {
                    expanded.Add(norm);
                }
            }
            _lines = [.. expanded];
        }

        _longestLineWidth = 0;
        foreach (var line in _lines)
        {
            _longestLineWidth = Math.Max(_longestLineWidth, AnsiEscape.StringWidth(line));
        }

        if (_yOffset > MaxYOffset())
        {
            GotoBottom();
        }
    }

    public string GetContent() => string.Join('\n', _lines);

    public void SetYOffset(int n) => _yOffset = Math.Clamp(n, 0, MaxYOffset());

    public void SetXOffset(int n)
    {
        if (SoftWrap)
        {
            return;
        }
        _xOffset = Math.Clamp(n, 0, MaxXOffset());
    }

    public void PageDown()
    {
        if (!AtBottom)
        {
            ScrollDown(MaxHeight());
        }
    }

    public void PageUp()
    {
        if (!AtTop)
        {
            ScrollUp(MaxHeight());
        }
    }

    public void HalfPageDown()
    {
        if (!AtBottom)
        {
            ScrollDown(MaxHeight() / 2);
        }
    }

    public void HalfPageUp()
    {
        if (!AtTop)
        {
            ScrollUp(MaxHeight() / 2);
        }
    }

    public void ScrollDown(int n)
    {
        if (AtBottom || n == 0 || _lines.Length == 0)
        {
            return;
        }
        SetYOffset(_yOffset + n);
    }

    public void ScrollUp(int n)
    {
        if (AtTop || n == 0 || _lines.Length == 0)
        {
            return;
        }
        SetYOffset(_yOffset - n);
    }

    public void ScrollLeft(int n) => SetXOffset(_xOffset - n);
    public void ScrollRight(int n) => SetXOffset(_xOffset + n);

    public int TotalLineCount()
    {
        var (total, _, _) = CalculateLine(0);
        return total;
    }

    public int VisibleLineCount() => VisibleLines().Count;

    public IReadOnlyList<string> GotoTop()
    {
        if (AtTop)
        {
            return [];
        }
        SetYOffset(0);
        return VisibleLines();
    }

    public IReadOnlyList<string> GotoBottom()
    {
        SetYOffset(MaxYOffset());
        return VisibleLines();
    }

    public (ViewportModel Model, Cmd? Command) Update(IMsg msg)
    {
        switch (msg)
        {
            case KeyPressMsg kp:
                if (KeyMatcher.Matches(kp, KeyMap.PageDown)) PageDown();
                else if (KeyMatcher.Matches(kp, KeyMap.PageUp)) PageUp();
                else if (KeyMatcher.Matches(kp, KeyMap.HalfPageDown)) HalfPageDown();
                else if (KeyMatcher.Matches(kp, KeyMap.HalfPageUp)) HalfPageUp();
                else if (KeyMatcher.Matches(kp, KeyMap.Down)) ScrollDown(1);
                else if (KeyMatcher.Matches(kp, KeyMap.Up)) ScrollUp(1);
                else if (KeyMatcher.Matches(kp, KeyMap.Left)) ScrollLeft(_horizontalStep);
                else if (KeyMatcher.Matches(kp, KeyMap.Right)) ScrollRight(_horizontalStep);
                break;

            case MouseWheelMsg wheel when MouseWheelEnabled:
                switch (wheel.Button)
                {
                    case MouseButton.WheelDown:
                        if ((wheel.Mod & KeyMod.Shift) != 0) ScrollRight(_horizontalStep);
                        else ScrollDown(MouseWheelDelta);
                        break;
                    case MouseButton.WheelUp:
                        if ((wheel.Mod & KeyMod.Shift) != 0) ScrollLeft(_horizontalStep);
                        else ScrollUp(MouseWheelDelta);
                        break;
                    case MouseButton.WheelLeft:
                        ScrollLeft(_horizontalStep);
                        break;
                    case MouseButton.WheelRight:
                        ScrollRight(_horizontalStep);
                        break;
                }
                break;
        }

        return (this, null);
    }

    public string View()
    {
        var w = _width;
        var h = _height;
        if (Style.GetWidth() != 0) w = Math.Min(w, Style.GetWidth());
        if (Style.GetHeight() != 0) h = Math.Min(h, Style.GetHeight());

        if (w <= 0 || h <= 0)
        {
            return string.Empty;
        }

        var contentWidth = Math.Max(0, w - Style.GetHorizontalFrameSize());
        var contentHeight = Math.Max(0, h - Style.GetVerticalFrameSize());
        var contents = new Style()
            .Width(contentWidth)
            .Height(contentHeight)
            .Render(string.Join('\n', VisibleLines()));

        return Style.UnsetWidth().UnsetHeight().Render(contents);
    }

    private int MaxYOffset()
    {
        var (total, _, _) = CalculateLine(0);
        return Math.Max(0, total - _height + Style.GetVerticalFrameSize());
    }

    private int MaxXOffset() => Math.Max(0, _longestLineWidth - _width);

    private int MaxWidth()
    {
        var gutterSize = LeftGutterFunc is not null
            ? AnsiEscape.StringWidth(LeftGutterFunc(new GutterContext(0, _lines.Length, false)))
            : 0;
        return Math.Max(0, _width - Style.GetHorizontalFrameSize() - gutterSize);
    }

    private int MaxHeight() => Math.Max(0, _height - Style.GetVerticalFrameSize());

    private (int Total, int RealIndex, int VirtualOffset) CalculateLine(int yOffset)
    {
        if (!SoftWrap)
        {
            return (_lines.Length, Math.Min(yOffset, _lines.Length), 0);
        }

        var maxWidth = Math.Max(1, MaxWidth());
        var total = 0;
        var ridx = 0;
        var voffset = 0;

        for (var i = 0; i < _lines.Length; i++)
        {
            var w = AnsiEscape.StringWidth(_lines[i]);
            var lineHeight = Math.Max(1, (int)Math.Ceiling((double)w / maxWidth));

            if (yOffset >= total && yOffset < total + lineHeight)
            {
                ridx = i;
                voffset = yOffset - total;
            }
            total += lineHeight;
        }

        if (yOffset >= total)
        {
            ridx = _lines.Length;
            voffset = 0;
        }

        return (total, ridx, voffset);
    }

    private List<string> VisibleLines()
    {
        var maxHeight = MaxHeight();
        var maxWidth = MaxWidth();

        if (maxHeight == 0 || maxWidth == 0)
        {
            return [];
        }

        var (total, ridx, voffset) = CalculateLine(_yOffset);
        var lines = new List<string>();
        if (total > 0 && ridx < _lines.Length)
        {
            var bottom = Math.Clamp(ridx + maxHeight, ridx, _lines.Length);
            for (var i = ridx; i < bottom; i++)
            {
                var line = _lines[i];
                if (StyleLineFunc is not null)
                {
                    line = StyleLineFunc(i).Render(line);
                }
                lines.Add(line);
            }
        }

        while (FillHeight && lines.Count < maxHeight)
        {
            lines.Add(string.Empty);
        }

        if (_xOffset == 0 && _longestLineWidth <= maxWidth)
        {
            return ApplyGutter(lines, total, ridx);
        }

        if (SoftWrap)
        {
            return ApplySoftWrap(lines, maxWidth, maxHeight, total, ridx, voffset);
        }

        for (var i = 0; i < lines.Count; i++)
        {
            lines[i] = AnsiText.Cut(lines[i], _xOffset, _xOffset + maxWidth);
        }

        return ApplyGutter(lines, total, ridx);
    }

    private List<string> ApplySoftWrap(List<string> lines, int maxWidth, int maxHeight, int total, int ridx, int voffset)
    {
        var wrapped = new List<string>(maxHeight);
        for (var i = 0; i < lines.Count; i++)
        {
            var line = lines[i];
            var lineWidth = AnsiEscape.StringWidth(line);
            if (lineWidth <= maxWidth)
            {
                if (LeftGutterFunc is not null)
                {
                    line = LeftGutterFunc(new GutterContext(i + ridx, total, false)) + line;
                }
                wrapped.Add(line);
                continue;
            }

            var idx = 0;
            while (lineWidth > idx)
            {
                var chunk = AnsiText.Cut(line, idx, idx + maxWidth);
                if (LeftGutterFunc is not null)
                {
                    chunk = LeftGutterFunc(new GutterContext(i + ridx, total, idx > 0)) + chunk;
                }
                wrapped.Add(chunk);
                idx += maxWidth;
            }
        }

        if (voffset >= wrapped.Count)
        {
            return [];
        }

        var count = Math.Min(maxHeight, wrapped.Count - voffset);
        return wrapped.GetRange(voffset, count);
    }

    private List<string> ApplyGutter(List<string> lines, int total, int ridx)
    {
        if (LeftGutterFunc is null)
        {
            return lines;
        }

        for (var i = 0; i < lines.Count; i++)
        {
            lines[i] = LeftGutterFunc(new GutterContext(i + ridx, total, false)) + lines[i];
        }
        return lines;
    }
}
