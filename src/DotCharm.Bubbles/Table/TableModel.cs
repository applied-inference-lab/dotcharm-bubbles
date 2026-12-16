using System.Text;
using DotCharm.Bubbles.Help;
using DotCharm.Bubbles.Key;
using DotCharm.Bubbles.Viewport;
using DotCharm.BubbleTea;
using DotCharm.Lipgloss;
using DotCharm.Lipgloss.Ansi;
using L = DotCharm.Lipgloss.Lipgloss;

namespace DotCharm.Bubbles.Table;

public sealed record Column(string Title, int Width);

public sealed class TableKeyMap : IKeyMap
{
    public KeyBinding LineUp { get; set; } = new(KeyBinding.WithKeys("up", "k"), KeyBinding.WithHelp("↑/k", "up"));
    public KeyBinding LineDown { get; set; } = new(KeyBinding.WithKeys("down", "j"), KeyBinding.WithHelp("↓/j", "down"));
    public KeyBinding PageUp { get; set; } = new(KeyBinding.WithKeys("b", "pgup"), KeyBinding.WithHelp("b/pgup", "page up"));
    public KeyBinding PageDown { get; set; } = new(KeyBinding.WithKeys("f", "pgdown", "space"), KeyBinding.WithHelp("f/pgdn", "page down"));
    public KeyBinding HalfPageUp { get; set; } = new(KeyBinding.WithKeys("u", "ctrl+u"), KeyBinding.WithHelp("u", "½ page up"));
    public KeyBinding HalfPageDown { get; set; } = new(KeyBinding.WithKeys("d", "ctrl+d"), KeyBinding.WithHelp("d", "½ page down"));
    public KeyBinding GotoTop { get; set; } = new(KeyBinding.WithKeys("home", "g"), KeyBinding.WithHelp("g/home", "go to start"));
    public KeyBinding GotoBottom { get; set; } = new(KeyBinding.WithKeys("end", "G"), KeyBinding.WithHelp("G/end", "go to end"));

    public static TableKeyMap DefaultKeyMap() => new();

    public IReadOnlyList<KeyBinding> ShortHelp() => [LineUp, LineDown];

    public IReadOnlyList<IReadOnlyList<KeyBinding>> FullHelp() =>
    [
        [LineUp, LineDown, GotoTop, GotoBottom],
        [PageUp, PageDown, HalfPageUp, HalfPageDown],
    ];
}

public sealed class TableStyles
{
    public Style Header { get; set; } = new();
    public Style Cell { get; set; } = new();
    public Style Selected { get; set; } = new();

    public static TableStyles DefaultStyles() => new()
    {
        Selected = new Style().Bold(true).Foreground(L.Color("212")),
        Header = new Style().Bold(true).Padding(0, 1),
        Cell = new Style().Padding(0, 1),
    };
}

/// <summary>
/// Scrollable, selectable tabular data component.
/// </summary>
public sealed class TableModel
{
    private List<Column> _cols = [];
    private List<IReadOnlyList<string>> _rows = [];
    private int _cursor;
    private bool _focus;
    private TableStyles _styles = TableStyles.DefaultStyles();
    private readonly ViewportModel _viewport = ViewportModel.New(ViewportModel.WithHeight(20));
    private int _start;
    private int _end;

    public TableKeyMap KeyMap { get; set; } = TableKeyMap.DefaultKeyMap();
    public HelpModel Help { get; set; } = HelpModel.New();

    public IReadOnlyList<Column> Columns => _cols;
    public IReadOnlyList<IReadOnlyList<string>> Rows => _rows;
    public int Cursor => _cursor;
    public bool Focused => _focus;
    public int Width => _viewport.Width;
    public int Height => _viewport.Height + L.Height(HeadersView());

    public TableStyles Styles
    {
        get => _styles;
        set
        {
            _styles = value;
            UpdateViewport();
        }
    }

    public TableModel(params Action<TableModel>[] opts)
    {
        foreach (var opt in opts)
        {
            opt(this);
        }
        UpdateViewport();
    }

    public static TableModel New(params Action<TableModel>[] opts) => new(opts);

    public static Action<TableModel> WithColumns(IEnumerable<Column> cols) => m => m._cols = [.. cols];
    public static Action<TableModel> WithRows(IEnumerable<IReadOnlyList<string>> rows) => m => m._rows = [.. rows];
    public static Action<TableModel> WithHeight(int h) => m => m._viewport.SetHeight(Math.Max(0, h - L.Height(m.HeadersView())));
    public static Action<TableModel> WithWidth(int w) => m => m._viewport.SetWidth(w);
    public static Action<TableModel> WithFocused(bool focused) => m => m._focus = focused;
    public static Action<TableModel> WithStyles(TableStyles styles) => m => m._styles = styles;
    public static Action<TableModel> WithKeyMap(TableKeyMap keyMap) => m => m.KeyMap = keyMap;

    public void SetStyles(TableStyles styles)
    {
        _styles = styles;
        UpdateViewport();
    }

    public void SetColumns(IEnumerable<Column> cols)
    {
        _cols = [.. cols];
        UpdateViewport();
    }

    public void SetRows(IEnumerable<IReadOnlyList<string>> rows)
    {
        _rows = [.. rows];
        _cursor = Math.Clamp(_cursor, 0, Math.Max(0, _rows.Count - 1));
        UpdateViewport();
    }

    public void SetWidth(int w)
    {
        _viewport.SetWidth(w);
        UpdateViewport();
    }

    public void SetHeight(int h)
    {
        _viewport.SetHeight(Math.Max(0, h - L.Height(HeadersView())));
        UpdateViewport();
    }

    public void Focus()
    {
        _focus = true;
        UpdateViewport();
    }

    public void Blur()
    {
        _focus = false;
        UpdateViewport();
    }

    public IReadOnlyList<string>? SelectedRow() =>
        _cursor >= 0 && _cursor < _rows.Count ? _rows[_cursor] : null;

    public void SetCursor(int n)
    {
        _cursor = Math.Clamp(n, 0, Math.Max(0, _rows.Count - 1));
        UpdateViewport();
    }

    public void MoveUp(int n)
    {
        _cursor = Math.Clamp(_cursor - n, 0, Math.Max(0, _rows.Count - 1));
        if (_cursor < _start)
        {
            _start = _cursor;
        }
        UpdateViewport();
    }

    public void MoveDown(int n)
    {
        _cursor = Math.Clamp(_cursor + n, 0, Math.Max(0, _rows.Count - 1));
        if (_viewport.Height > 0 && _cursor >= _start + _viewport.Height)
        {
            _start = _cursor - _viewport.Height + 1;
        }
        UpdateViewport();
    }

    public void GotoTop() => MoveUp(_rows.Count);
    public void GotoBottom() => MoveDown(_rows.Count);

    public void FromValues(string value, string separator)
    {
        var rows = new List<IReadOnlyList<string>>();
        foreach (var line in value.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n'))
        {
            if (string.IsNullOrEmpty(line)) continue;
            rows.Add(line.Split(separator));
        }
        SetRows(rows);
    }

    public (TableModel Model, Cmd? Command) Update(IMsg msg)
    {
        if (!_focus)
        {
            return (this, null);
        }

        if (msg is KeyPressMsg kp)
        {
            if (KeyMatcher.Matches(kp, KeyMap.LineUp)) MoveUp(1);
            else if (KeyMatcher.Matches(kp, KeyMap.LineDown)) MoveDown(1);
            else if (KeyMatcher.Matches(kp, KeyMap.PageUp)) MoveUp(_viewport.Height);
            else if (KeyMatcher.Matches(kp, KeyMap.PageDown)) MoveDown(_viewport.Height);
            else if (KeyMatcher.Matches(kp, KeyMap.HalfPageUp)) MoveUp(_viewport.Height / 2);
            else if (KeyMatcher.Matches(kp, KeyMap.HalfPageDown)) MoveDown(_viewport.Height / 2);
            else if (KeyMatcher.Matches(kp, KeyMap.GotoTop)) GotoTop();
            else if (KeyMatcher.Matches(kp, KeyMap.GotoBottom)) GotoBottom();
        }

        return (this, null);
    }

    public string View() => HeadersView() + "\n" + _viewport.View();

    public string HelpView() => Help.View(KeyMap);

    public void UpdateViewport()
    {
        var renderedRows = new List<string>(_rows.Count);
        if (_cursor >= 0 && _rows.Count > 0)
        {
            _start = Math.Clamp(_cursor - Math.Max(0, _viewport.Height - 1), 0, _start);
            _end = Math.Clamp(_start + _viewport.Height, 0, _rows.Count);
            if (_cursor >= _end)
            {
                _end = _cursor + 1;
                _start = Math.Max(0, _end - _viewport.Height);
            }
        }
        else
        {
            _start = 0;
            _end = Math.Min(_viewport.Height, _rows.Count);
        }

        for (var i = 0; i < _rows.Count; i++)
        {
            renderedRows.Add(RenderRow(i));
        }

        var totalColWidth = _cols.Sum(static c => c.Width + 2);
        if (_viewport.Width <= 0 && totalColWidth > 0)
        {
            _viewport.SetWidth(totalColWidth);
        }

        _viewport.SetContentLines(renderedRows);
        _viewport.SetYOffset(_start);
    }

    private string HeadersView()
    {
        var cells = new List<string>(_cols.Count);
        foreach (var col in _cols)
        {
            if (col.Width <= 0) continue;
            var truncated = AnsiEscape.Truncate(col.Title, col.Width, "…");
            var cell = new Style().Width(col.Width).MaxWidth(col.Width).Inline(true).Render(truncated);
            cells.Add(_styles.Header.Render(cell));
        }
        return L.JoinHorizontal(DotCharm.Lipgloss.Position.Top, [.. cells]);
    }

    private string RenderRow(int rowIdx)
    {
        var row = _rows[rowIdx];
        var cells = new List<string>(_cols.Count);
        for (var i = 0; i < _cols.Count; i++)
        {
            var col = _cols[i];
            if (col.Width <= 0) continue;
            var val = i < row.Count ? row[i] : string.Empty;
            var truncated = AnsiEscape.Truncate(val, col.Width, "…");
            var cell = new Style().Width(col.Width).MaxWidth(col.Width).Inline(true).Render(truncated);
            cells.Add(_styles.Cell.Render(cell));
        }

        var rendered = L.JoinHorizontal(DotCharm.Lipgloss.Position.Top, [.. cells]);
        if (rowIdx == _cursor)
        {
            return _styles.Selected.Render(rendered);
        }
        return rendered;
    }
}
