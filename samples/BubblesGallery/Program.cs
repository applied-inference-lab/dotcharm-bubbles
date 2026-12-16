using System.Text;
using DotCharm.Bubbles.Cursor;
using DotCharm.Bubbles.FilePicker;
using DotCharm.Bubbles.Help;
using DotCharm.Bubbles.Key;
using DotCharm.Bubbles.List;
using DotCharm.Bubbles.Paginator;
using DotCharm.Bubbles.Progress;
using DotCharm.Bubbles.Spinner;
using DotCharm.Bubbles.Stopwatch;
using DotCharm.Bubbles.Table;
using DotCharm.Bubbles.TextArea;
using DotCharm.Bubbles.TextInput;
using DotCharm.Bubbles.Timer;
using DotCharm.Bubbles.Tree;
using DotCharm.Bubbles.Viewport;
using DotCharm.BubbleTea;
using DotCharm.Lipgloss;
using L = DotCharm.Lipgloss.Lipgloss;

Console.OutputEncoding = Encoding.UTF8;

if (args.Contains("--snapshot", StringComparer.OrdinalIgnoreCase))
{
    Console.WriteLine(GallerySnapshots.RenderDashboardSnapshot());
    return;
}

if (args.Contains("--parity", StringComparer.OrdinalIgnoreCase))
{
    Console.Write(GallerySnapshots.RenderParitySheet());
    return;
}

IReadOnlyList<DemoEntry> demos =
[
    new("spinner", "Spinner", "12 animated presets (←/→ switch)", static () => new SpinnerDemo()),
    new("progress", "Progress", "Harmonica spring + CIELAB gradient (+/-)", static () => new ProgressDemo()),
    new("textinput", "TextInput", "Single-line input + Tab suggestions", static () => new TextInputDemo()),
    new("textarea", "TextArea", "Multi-line editor with line numbers", static () => new TextAreaDemo()),
    new("table", "Table", "Scrollable, selectable data grid", static () => new TableDemo()),
    new("list", "List", "Paginated list with / fuzzy filter", static () => new ListDemo()),
    new("viewport", "Viewport", "Scrollable text pane (↑/↓/PgUp/PgDn)", static () => new ViewportDemo()),
    new("tree", "Tree", "Collapsible hierarchy (Enter/←/→)", static () => new TreeDemo()),
    new("filepicker", "FilePicker", "Interactive filesystem browser", static () => new FilePickerDemo()),
    new("timer", "Timer & Stopwatch", "Countdown & count-up (Space/r)", static () => new TimerStopwatchDemo()),
    new("paginator", "Paginator", "Dots & Arabic pagination (←/→/t)", static () => new PaginatorDemo()),
    new("help", "Help & Key", "Short/full keymap (? toggle)", static () => new HelpDemo()),
    new("cursor", "Cursor", "Virtual cursor modes (1/2/3)", static () => new CursorDemo()),
];

Tea.NewProgram(new GalleryRootModel(demos)).Run();

sealed record DemoEntry(string Slug, string Name, string Description, Func<IModel> Create);

sealed class GalleryRootModel(IReadOnlyList<DemoEntry> demos) : IModel
{
    private GalleryLauncherModel _launcher = new(demos);
    private IModel? _activeDemo;

    public Cmd? Init() => _launcher.Init();

    public (IModel Model, Cmd? Command) Update(IMsg msg)
    {
        if (_activeDemo is null)
        {
            var (nextLauncher, cmd) = _launcher.Update(msg);
            _launcher = (GalleryLauncherModel)nextLauncher;
            if (_launcher.Selected is not null)
            {
                _activeDemo = _launcher.Selected.Create();
                _launcher.ClearSelection();
                return (this, Tea.Batch(Tea.ClearScreen, _activeDemo.Init()));
            }
            if (_launcher.ShouldQuit)
            {
                return (this, Tea.Quit);
            }
            return (this, cmd);
        }

        if (msg is KeyPressMsg kp && kp.Matches("ctrl+c"))
        {
            _activeDemo = null;
            return (this, Tea.ClearScreen);
        }

        var (nextDemo, demoCmd) = _activeDemo.Update(msg);
        if (ReferenceEquals(demoCmd, (Cmd)Tea.Quit) || IsQuitCmd(demoCmd))
        {
            _activeDemo = null;
            return (this, Tea.ClearScreen);
        }

        _activeDemo = nextDemo;
        return (this, demoCmd);
    }

    public View View() => _activeDemo is not null ? _activeDemo.View() : _launcher.View();

    private static bool IsQuitCmd(Cmd? cmd)
    {
        if (cmd is null) return false;
        return cmd.Method == ((Cmd)Tea.Quit).Method;
    }
}

sealed class GalleryLauncherModel(IReadOnlyList<DemoEntry> demos) : IModel
{
    private int _cursor;

    public DemoEntry? Selected { get; private set; }
    public bool ShouldQuit { get; private set; }

    public void ClearSelection() => Selected = null;

    private static readonly Style TitleStyle = new Style()
        .Bold(true)
        .Foreground(L.Color("#FAFAFA"))
        .Background(L.Color("#7D56F4"))
        .Padding(0, 1);

    private static readonly Style SelectedStyle = new Style()
        .Bold(true)
        .Foreground(L.Color("#FF75B5"));

    private static readonly Style NameStyle = new Style()
        .Bold(true)
        .Foreground(L.Color("#E2E8F0"));

    private static readonly Style DimStyle = new Style()
        .Foreground(L.Color("241"));

    public Cmd? Init() => null;

    public (IModel Model, Cmd? Command) Update(IMsg msg) => msg switch
    {
        KeyPressMsg kp when kp.Matches("up", "k") =>
            UpdateCursor((_cursor - 1 + demos.Count) % demos.Count),
        KeyPressMsg kp when kp.Matches("down", "j") =>
            UpdateCursor((_cursor + 1) % demos.Count),
        KeyPressMsg kp when kp.Matches("home", "g") =>
            UpdateCursor(0),
        KeyPressMsg kp when kp.Matches("end", "G") =>
            UpdateCursor(demos.Count - 1),
        KeyPressMsg kp when kp.Matches("enter", " ") =>
            SelectCurrent(),
        KeyPressMsg kp when kp.Matches("q", "ctrl+c", "esc") =>
            QuitLauncher(),
        _ => (this, null),
    };

    private (IModel, Cmd?) UpdateCursor(int next)
    {
        _cursor = next;
        return (this, null);
    }

    private (IModel, Cmd?) SelectCurrent()
    {
        Selected = demos[_cursor];
        return (this, null);
    }

    private (IModel, Cmd?) QuitLauncher()
    {
        Selected = null;
        ShouldQuit = true;
        return (this, null);
    }

    public View View()
    {
        var sb = new StringBuilder();
        sb.AppendLine();
        sb.Append("  ").AppendLine(TitleStyle.Render($"DotCharm.Bubbles Gallery ({demos.Count} components)"));
        sb.AppendLine();

        for (var i = 0; i < demos.Count; i++)
        {
            var entry = demos[i];
            var isSelected = i == _cursor;
            var prefix = isSelected ? SelectedStyle.Render("  > ") : "    ";
            var name = (isSelected ? SelectedStyle : NameStyle).Render(entry.Name.PadRight(20));
            var desc = DimStyle.Render(entry.Description);
            sb.Append(prefix).Append(name).Append(' ').AppendLine(desc);
        }

        sb.AppendLine();
        sb.Append("  ").AppendLine(DimStyle.Render("↑/↓ or j/k: move • Enter: open demo • q/Esc: quit"));
        return new View(sb.ToString()) { AltScreen = true, WindowTitle = "DotCharm.Bubbles Gallery" };
    }
}

static class DemoFrame
{
    private static readonly Style HeaderStyle = new Style()
        .Bold(true)
        .Foreground(L.Color("#FAFAFA"))
        .Background(L.Color("62"))
        .Padding(0, 1);

    private static readonly Style FooterStyle = new Style()
        .Foreground(L.Color("241"));

    public static View Wrap(string title, string body, string hint = "Esc: back to gallery") =>
        new($"\n  {HeaderStyle.Render(title)}\n\n{body}\n\n  {FooterStyle.Render(hint)}\n")
        {
            AltScreen = true,
            WindowTitle = $"DotCharm.Bubbles — {title}",
        };
}

sealed class SpinnerDemo : IModel
{
    private static readonly (string Name, Spinner Preset)[] Presets =
    [
        ("Line", Spinners.Line),
        ("Dot", Spinners.Dot),
        ("MiniDot", Spinners.MiniDot),
        ("Jump", Spinners.Jump),
        ("Pulse", Spinners.Pulse),
        ("Points", Spinners.Points),
        ("Globe", Spinners.Globe),
        ("Moon", Spinners.Moon),
        ("Monkey", Spinners.Monkey),
        ("Meter", Spinners.Meter),
        ("Hamburger", Spinners.Hamburger),
        ("Ellipsis", Spinners.Ellipsis),
    ];

    private int _index = 2;
    private readonly SpinnerModel _spinner = SpinnerModel.New(
        SpinnerModel.WithSpinner(Spinners.MiniDot),
        SpinnerModel.WithStyle(new Style().Foreground(L.Color("205"))));

    public Cmd? Init() => _spinner.Tick;

    public (IModel Model, Cmd? Command) Update(IMsg msg)
    {
        if (msg is KeyPressMsg kp)
        {
            if (kp.Matches("esc", "q", "ctrl+c")) return (this, Tea.Quit);
            if (kp.Matches("right", "l"))
            {
                _index = (_index + 1) % Presets.Length;
                _spinner.Spinner = Presets[_index].Preset;
                return (this, _spinner.Tick);
            }
            if (kp.Matches("left", "h"))
            {
                _index = (_index - 1 + Presets.Length) % Presets.Length;
                _spinner.Spinner = Presets[_index].Preset;
                return (this, _spinner.Tick);
            }
        }
        (_, var cmd) = _spinner.Update(msg);
        return (this, cmd);
    }

    public View View() => DemoFrame.Wrap(
        "Spinner",
        $"  {_spinner.View()}  Preset: {Presets[_index].Name} ({_index + 1}/{Presets.Length})",
        "←/→: switch preset • Esc/q: back to gallery");
}

sealed class ProgressDemo : IModel
{
    private readonly ProgressModel _progress = ProgressModel.New(
        ProgressModel.WithDefaultBlend(),
        ProgressModel.WithWidth(48));

    public Cmd? Init() => _progress.SetPercent(0.5);

    public (IModel Model, Cmd? Command) Update(IMsg msg)
    {
        if (msg is KeyPressMsg kp)
        {
            if (kp.Matches("esc", "q", "ctrl+c")) return (this, Tea.Quit);
            if (kp.Matches("+", "=", "right", "up")) return (this, _progress.IncrPercent(0.15));
            if (kp.Matches("-", "left", "down")) return (this, _progress.DecrPercent(0.15));
        }
        (_, var cmd) = _progress.Update(msg);
        return (this, cmd);
    }

    public View View() => DemoFrame.Wrap(
        "Progress (Harmonica Spring + CIELAB Blend)",
        $"  {_progress.View()}\n\n  Target: {_progress.Percent:P0}",
        "+/- or ↑/↓: animate • Esc/q: back to gallery");
}

sealed class TextInputDemo : IModel
{
    private readonly TextInputModel _input = TextInputModel.New();
    private string? _submitted;

    public TextInputDemo()
    {
        _input.Prompt = "  Package > ";
        _input.Placeholder = "DotCharm.Bubbles";
        _input.ShowSuggestions = true;
        _input.SetSuggestions(["DotCharm.Bubbles", "DotCharm.BubbleTea", "DotCharm.Lipgloss", "DotCharm.Harmonica"]);
        _input.Width = 44;
    }

    public Cmd? Init() => _input.Focus();

    public (IModel Model, Cmd? Command) Update(IMsg msg)
    {
        if (msg is KeyPressMsg kp)
        {
            if (kp.Matches("esc", "ctrl+c")) return (this, Tea.Quit);
            if (kp.Matches("enter"))
            {
                _submitted = _input.Value;
                return (this, null);
            }
        }
        (_, var cmd) = _input.Update(msg);
        return (this, cmd);
    }

    public View View()
    {
        var body = _input.View();
        if (_submitted is not null)
        {
            body += $"\n\n  Submitted: {_submitted}";
        }
        return DemoFrame.Wrap(
            "TextInput",
            body,
            "Type text • Tab: accept suggestion • Enter: submit • Esc: back to gallery");
    }
}

sealed class TextAreaDemo : IModel
{
    private readonly TextAreaModel _area = TextAreaModel.New();

    public TextAreaDemo()
    {
        _area.SetWidth(54);
        _area.SetHeight(8);
        _area.Placeholder = "Type multiple lines here...";
        _area.SetValue("Hello from DotCharm.Bubbles!\nEdit me across multiple lines.");
    }

    public Cmd? Init() => _area.Focus();

    public (IModel Model, Cmd? Command) Update(IMsg msg)
    {
        if (msg is KeyPressMsg kp && kp.Matches("esc", "ctrl+c"))
        {
            return (this, Tea.Quit);
        }
        (_, var cmd) = _area.Update(msg);
        return (this, cmd);
    }

    public View View() => DemoFrame.Wrap(
        "TextArea",
        _area.View(),
        "Type/Enter/Arrow keys to edit • Esc: back to gallery");
}

sealed class TableDemo : IModel
{
    private readonly TableModel _table = TableModel.New(
        TableModel.WithColumns([
            new Column("Package", 20),
            new Column("Version", 10),
            new Column("Role", 30),
        ]),
        TableModel.WithRows([
            ["DotCharm.Harmonica", "1.0.0", "Spring & projectile physics"],
            ["DotCharm.Lipgloss", "1.0.1", "Styling, layout & borders"],
            ["DotCharm.BubbleTea", "1.0.0", "Elm-architecture TUI runtime"],
            ["DotCharm.Bubbles", "1.0.0", "Reusable TUI components"],
        ]),
        TableModel.WithWidth(66),
        TableModel.WithHeight(7),
        TableModel.WithFocused(true));

    public Cmd? Init() => null;

    public (IModel Model, Cmd? Command) Update(IMsg msg)
    {
        if (msg is KeyPressMsg kp && kp.Matches("esc", "q", "ctrl+c"))
        {
            return (this, Tea.Quit);
        }
        _table.Update(msg);
        return (this, null);
    }

    public View View()
    {
        var box = new Style().Border(L.RoundedBorder()).BorderForeground(L.Color("240")).Render(_table.View());
        var selected = _table.SelectedRow();
        var info = selected is not null ? $"  Selected: {selected[0]} ({selected[1]})" : string.Empty;
        return DemoFrame.Wrap("Table", $"{box}\n\n{info}", "↑/↓ or j/k: move • g/G: top/bottom • Esc/q: back to gallery");
    }
}

sealed class ListDemo : IModel
{
    private readonly ListModel _list;

    public ListDemo()
    {
        _list = ListModel.New(
            [
                new SimpleItem("Spinner", "Animated loading indicator"),
                new SimpleItem("Progress", "Harmonica spring progress bar"),
                new SimpleItem("TextInput", "Single-line text field"),
                new SimpleItem("TextArea", "Multi-line text editor"),
                new SimpleItem("Table", "Tabular data grid"),
                new SimpleItem("Viewport", "Scrollable text area"),
                new SimpleItem("FilePicker", "Local directory browser"),
                new SimpleItem("Tree", "Collapsible tree view"),
            ],
            new DefaultDelegate(),
            52,
            14);
        _list.Title = "Bubbles Components";
        _list.ShowHelp = false;
    }

    public Cmd? Init() => null;

    public (IModel Model, Cmd? Command) Update(IMsg msg)
    {
        if (msg is KeyPressMsg kp && _list.FilterState != FilterState.Filtering && kp.Matches("esc", "q", "ctrl+c"))
        {
            return (this, Tea.Quit);
        }
        (_, var cmd) = _list.Update(msg);
        return (this, cmd);
    }

    public View View() => DemoFrame.Wrap(
        "List",
        _list.View(),
        "↑/↓: move • /: filter • ←/→: page • Esc/q: back to gallery");
}

sealed class ViewportDemo : IModel
{
    private readonly ViewportModel _vp = ViewportModel.New(
        ViewportModel.WithWidth(60),
        ViewportModel.WithHeight(10));

    public ViewportDemo()
    {
        _vp.Style = new Style().Border(L.RoundedBorder()).BorderForeground(L.Color("63")).Padding(0, 1);
        var lines = Enumerable.Range(1, 30)
            .Select(i => $"Line {i,2}: Streaming string assembly keeps output SSH-safe.");
        _vp.SetContent(string.Join('\n', lines));
    }

    public Cmd? Init() => null;

    public (IModel Model, Cmd? Command) Update(IMsg msg)
    {
        if (msg is KeyPressMsg kp && kp.Matches("esc", "q", "ctrl+c"))
        {
            return (this, Tea.Quit);
        }
        _vp.Update(msg);
        return (this, null);
    }

    public View View() => DemoFrame.Wrap(
        $"Viewport ({_vp.ScrollPercent():P0})",
        _vp.View(),
        "↑/↓/PgUp/PgDn: scroll • Esc/q: back to gallery");
}

sealed class TreeDemo : IModel
{
    private readonly TreeModel _tree;

    public TreeDemo()
    {
        var root = new TreeNode("dotcharm-bubbles",
            new TreeNode("src",
                new TreeNode("DotCharm.Bubbles",
                    new TreeNode("ListModel.cs"),
                    new TreeNode("TableModel.cs"),
                    new TreeNode("TreeModel.cs"))),
            new TreeNode("tests",
                new TreeNode("ComponentTests.cs"),
                new TreeNode("GoldenParityTests.cs")),
            new TreeNode("samples",
                new TreeNode("BubblesGallery")));
        _tree = TreeModel.New(root, 50, 12);
    }

    public Cmd? Init() => null;

    public (IModel Model, Cmd? Command) Update(IMsg msg)
    {
        if (msg is KeyPressMsg kp && kp.Matches("esc", "q", "ctrl+c"))
        {
            return (this, Tea.Quit);
        }
        _tree.Update(msg);
        return (this, null);
    }

    public View View() => DemoFrame.Wrap(
        "Tree",
        _tree.View(),
        "↑/↓: move • Enter: toggle • ←/→: close/open • Esc/q: back to gallery");
}

sealed class FilePickerDemo : IModel
{
    private readonly FilePickerModel _fp = FilePickerModel.New();
    private string? _selectedFile;

    public FilePickerDemo()
    {
        _fp.CurrentDirectory = Directory.GetCurrentDirectory();
        _fp.Height = 12;
        _fp.AutoHeight = false;
    }

    public Cmd? Init() => _fp.Init();

    public (IModel Model, Cmd? Command) Update(IMsg msg)
    {
        if (msg is KeyPressMsg kp && kp.Matches("q", "ctrl+c"))
        {
            return (this, Tea.Quit);
        }

        var (didSelect, path) = _fp.DidSelectFile(msg);
        if (didSelect)
        {
            _selectedFile = path;
        }

        (_, var cmd) = _fp.Update(msg);
        return (this, cmd);
    }

    public View View()
    {
        var body = _fp.View();
        if (_selectedFile is not null)
        {
            body += $"\n\n  Selected: {_selectedFile}";
        }
        return DemoFrame.Wrap(
            $"FilePicker ({_fp.CurrentDirectory})",
            body,
            "↑/↓: move • Enter/→: open/select • h/Backspace: parent • q: back to gallery");
    }
}

sealed class TimerStopwatchDemo : IModel
{
    private readonly TimerModel _timer = TimerModel.New(TimeSpan.FromSeconds(30));
    private readonly StopwatchModel _sw = StopwatchModel.New();

    public Cmd? Init() => Tea.Batch(_timer.Init(), _sw.Start());

    public (IModel Model, Cmd? Command) Update(IMsg msg)
    {
        if (msg is KeyPressMsg kp)
        {
            if (kp.Matches("esc", "q", "ctrl+c")) return (this, Tea.Quit);
            if (kp.Matches(" ")) return (this, Tea.Batch(_timer.Toggle(), _sw.Toggle()));
            if (kp.Matches("r")) return (this, _sw.Reset());
        }
        (_, var c1) = _timer.Update(msg);
        (_, var c2) = _sw.Update(msg);
        return (this, Tea.Batch(c1, c2));
    }

    public View View() => DemoFrame.Wrap(
        "Timer & Stopwatch",
        $"  Countdown Timer: {_timer.View()}\n  Stopwatch:       {_sw.View()}",
        "Space: start/stop • r: reset stopwatch • Esc/q: back to gallery");
}

sealed class PaginatorDemo : IModel
{
    private readonly PaginatorModel _paginator = PaginatorModel.New(PaginatorModel.WithPerPage(4));
    private readonly string[] _items = Enumerable.Range(1, 18).Select(i => $"Item #{i}").ToArray();

    public PaginatorDemo()
    {
        _paginator.SetTotalPages(_items.Length);
        _paginator.Type = PaginatorType.Dots;
    }

    public Cmd? Init() => null;

    public (IModel Model, Cmd? Command) Update(IMsg msg)
    {
        if (msg is KeyPressMsg kp)
        {
            if (kp.Matches("esc", "q", "ctrl+c")) return (this, Tea.Quit);
            if (kp.Matches("t"))
            {
                _paginator.Type = _paginator.Type == PaginatorType.Dots
                    ? PaginatorType.Arabic
                    : PaginatorType.Dots;
                return (this, null);
            }
        }
        _paginator.Update(msg);
        return (this, null);
    }

    public View View()
    {
        var (start, end) = _paginator.GetSliceBounds(_items.Length);
        var slice = string.Join('\n', _items[start..end].Select(s => $"  • {s}"));
        return DemoFrame.Wrap(
            "Paginator",
            $"{slice}\n\n  {_paginator.View()}",
            "←/→: change page • t: toggle Dots/Arabic • Esc/q: back to gallery");
    }
}

sealed class HelpDemo : IModel, IKeyMap
{
    private readonly HelpModel _help = HelpModel.New();
    private readonly KeyBinding _up = new(KeyBinding.WithKeys("up", "k"), KeyBinding.WithHelp("↑/k", "move up"));
    private readonly KeyBinding _down = new(KeyBinding.WithKeys("down", "j"), KeyBinding.WithHelp("↓/j", "move down"));
    private readonly KeyBinding _toggle = new(KeyBinding.WithKeys("?"), KeyBinding.WithHelp("?", "toggle full help"));
    private readonly KeyBinding _quit = new(KeyBinding.WithKeys("q", "esc"), KeyBinding.WithHelp("q/esc", "back"));

    public IReadOnlyList<KeyBinding> ShortHelp() => [_up, _down, _toggle, _quit];
    public IReadOnlyList<IReadOnlyList<KeyBinding>> FullHelp() => [[_up, _down], [_toggle, _quit]];

    public Cmd? Init() => null;

    public (IModel Model, Cmd? Command) Update(IMsg msg)
    {
        if (msg is KeyPressMsg kp)
        {
            if (kp.Matches("esc", "q", "ctrl+c")) return (this, Tea.Quit);
            if (kp.Matches("?")) _help.ShowAll = !_help.ShowAll;
        }
        return (this, null);
    }

    public View View() => DemoFrame.Wrap(
        "Help & Key",
        $"  {_help.View(this)}",
        "?: toggle short/full help • Esc/q: back to gallery");
}

sealed class CursorDemo : IModel
{
    private readonly CursorModel _cursor = CursorModel.New();

    public CursorDemo()
    {
        _cursor.SetChar("A");
    }

    public Cmd? Init() => _cursor.Focus();

    public (IModel Model, Cmd? Command) Update(IMsg msg)
    {
        if (msg is KeyPressMsg kp)
        {
            if (kp.Matches("esc", "q", "ctrl+c")) return (this, Tea.Quit);
            if (kp.Matches("1")) return (this, _cursor.SetMode(CursorMode.Blink));
            if (kp.Matches("2")) return (this, _cursor.SetMode(CursorMode.Static));
            if (kp.Matches("3")) return (this, _cursor.SetMode(CursorMode.Hide));
        }
        (_, var cmd) = _cursor.Update(msg);
        return (this, cmd);
    }

    public View View() => DemoFrame.Wrap(
        "Cursor",
        $"  Mode: {_cursor.Mode}   Cursor: [{_cursor.View()}]",
        "1: Blink • 2: Static • 3: Hide • Esc/q: back to gallery");
}

static class GallerySnapshots
{
    public static string RenderDashboardSnapshot()
    {
        var list = ListModel.New(
            [
                new SimpleItem("Spinner & Progress", "Animated frames & Harmonica spring bars"),
                new SimpleItem("TextInput & TextArea", "Single/multi-line editing with virtual cursor"),
                new SimpleItem("Table & Tree", "Selectable rows & collapsible hierarchy"),
                new SimpleItem("Viewport & Paginator", "Scrollable panes & page bounds"),
            ],
            new DefaultDelegate(),
            36,
            12);
        list.Title = "DotCharm.Bubbles";
        list.ShowHelp = false;

        var table = TableModel.New(
            TableModel.WithColumns([new Column("Component", 16), new Column("Status", 10)]),
            TableModel.WithRows([
                ["Spinner", "Ready"],
                ["Progress", "Ready"],
                ["TextInput", "Ready"],
                ["TextArea", "Ready"],
                ["Table", "Ready"],
                ["List", "Ready"],
            ]),
            TableModel.WithWidth(30),
            TableModel.WithHeight(7),
            TableModel.WithFocused(true));

        var progress = ProgressModel.New(ProgressModel.WithDefaultBlend(), ProgressModel.WithWidth(32));
        var spinner = SpinnerModel.New(SpinnerModel.WithSpinner(Spinners.MiniDot),
            SpinnerModel.WithStyle(new Style().Foreground(L.Color("205"))));
        var input = TextInputModel.New();
        input.Prompt = "> ";
        input.SetValue("applied-inference-lab");
        var paginator = PaginatorModel.New(PaginatorModel.WithPerPage(2));
        paginator.SetTotalPages(6);
        paginator.Type = PaginatorType.Dots;
        var timer = TimerModel.New(TimeSpan.FromSeconds(45));
        var help = HelpModel.New();

        var card = new Style().Border(L.RoundedBorder()).BorderForeground(L.Color("63")).Padding(0, 1);
        var left = card.Render(list.View());
        var right = card.Render(string.Join('\n',
            $"{spinner.View()}  Progress: {progress.ViewAs(0.75)}",
            $"Timer: {timer.View()}   Pages: {paginator.View()}",
            "",
            input.View(),
            "",
            table.View()));
        return L.JoinHorizontal(DotCharm.Lipgloss.Position.Top, left, "  ", right) + "\n\n  " +
               help.ShortHelpView([
                   new KeyBinding(KeyBinding.WithKeys("up", "down"), KeyBinding.WithHelp("↑/↓", "navigate")),
                   new KeyBinding(KeyBinding.WithKeys("enter"), KeyBinding.WithHelp("enter", "open")),
                   new KeyBinding(KeyBinding.WithKeys("q"), KeyBinding.WithHelp("q", "quit")),
               ]);
    }

    public static string RenderParitySheet()
    {
        var sp = SpinnerModel.New(SpinnerModel.WithSpinner(Spinners.MiniDot));
        var pr = ProgressModel.New(ProgressModel.WithDefaultBlend(), ProgressModel.WithWidth(34));
        var pg = PaginatorModel.New(PaginatorModel.WithPerPage(3));
        pg.SetTotalPages(6);
        pg.Type = PaginatorType.Dots;
        pg.NextPage();

        var ti = TextInputModel.New();
        ti.Prompt = "> ";
        ti.SetValue("applied-inference-lab");

        var tbl = TableModel.New(
            TableModel.WithColumns([new Column("Component", 12), new Column("Status", 8)]),
            TableModel.WithRows([["Spinner", "Ready"], ["Progress", "Ready"], ["Table", "Ready"]]),
            TableModel.WithWidth(28),
            TableModel.WithHeight(4),
            TableModel.WithFocused(true));

        var hm = HelpModel.New();
        IReadOnlyList<KeyBinding> keys =
        [
            new(KeyBinding.WithKeys("up", "k"), KeyBinding.WithHelp("↑/k", "up")),
            new(KeyBinding.WithKeys("down", "j"), KeyBinding.WithHelp("↓/j", "down")),
            new(KeyBinding.WithKeys("q"), KeyBinding.WithHelp("q", "quit")),
        ];

        return string.Join('\n',
            $"{sp.View()}  Spinner: MiniDot",
            $"Progress: {pr.ViewAs(0.75)}",
            $"Paginator: {pg.View()}",
            $"Input: {ti.View()}",
            "",
            tbl.View(),
            "",
            hm.ShortHelpView(keys));
    }
}
