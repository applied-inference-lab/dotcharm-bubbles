using System.Text;
using DotCharm.Bubbles.Help;
using DotCharm.Bubbles.Key;
using DotCharm.Bubbles.List;
using DotCharm.Bubbles.Paginator;
using DotCharm.Bubbles.Progress;
using DotCharm.Bubbles.Spinner;
using DotCharm.Bubbles.Table;
using DotCharm.Bubbles.TextArea;
using DotCharm.Bubbles.TextInput;
using DotCharm.Bubbles.Timer;
using DotCharm.Bubbles.Tree;
using DotCharm.Bubbles.Viewport;
using DotCharm.BubbleTea;
using DotCharm.Lipgloss;
using L = DotCharm.Lipgloss.Lipgloss;

if (args.Contains("--snapshot", StringComparer.OrdinalIgnoreCase))
{
    Console.OutputEncoding = Encoding.UTF8;
    Console.WriteLine(new GalleryModel().RenderSnapshot());
    return;
}

if (args.Contains("--parity", StringComparer.OrdinalIgnoreCase))
{
    Console.OutputEncoding = Encoding.UTF8;
    Console.Write(GalleryModel.RenderParitySheet());
    return;
}

Tea.NewProgram(new GalleryModel()).Run();

file sealed class GalleryModel : IModel
{
    private readonly ListModel _list;
    private readonly TableModel _table;
    private readonly ProgressModel _progress;
    private readonly SpinnerModel _spinner;
    private readonly TextInputModel _input;
    private readonly TextAreaModel _textArea;
    private readonly ViewportModel _viewport;
    private readonly TreeModel _tree;
    private readonly PaginatorModel _paginator;
    private readonly TimerModel _timer;
    private readonly HelpModel _help;

    public GalleryModel()
    {
        _list = ListModel.New(
            [
                new SimpleItem("Spinner & Progress", "Animated frames & Harmonica spring bars"),
                new SimpleItem("TextInput & TextArea", "Single/multi-line editing with virtual cursor"),
                new SimpleItem("Table & Tree", "Selectable rows & collapsible hierarchy"),
                new SimpleItem("Viewport & Paginator", "Scrollable panes & page bounds"),
            ],
            new DefaultDelegate(),
            36,
            12);
        _list.Title = "DotCharm.Bubbles";
        _list.ShowHelp = false;

        _table = TableModel.New(
            TableModel.WithColumns([new Column("Component", 16), new Column("Status", 10)]),
            TableModel.WithRows([
                ["Spinner", "Ready"],
                ["Progress", "Ready"],
                ["TextInput", "Ready"],
                ["TextArea", "Ready"],
                ["Table", "Ready"],
                ["List", "Ready"],
                ["FilePicker", "Ready"],
                ["Tree", "Ready"],
            ]),
            TableModel.WithWidth(30),
            TableModel.WithHeight(7),
            TableModel.WithFocused(true));

        _progress = ProgressModel.New(ProgressModel.WithDefaultBlend(), ProgressModel.WithWidth(32));
        _spinner = SpinnerModel.New(SpinnerModel.WithSpinner(Spinners.MiniDot),
            SpinnerModel.WithStyle(new Style().Foreground(L.Color("205"))));

        _input = TextInputModel.New();
        _input.Prompt = "> ";
        _input.Placeholder = "SSH-safe streaming input";
        _input.SetValue("applied-inference-lab");

        _textArea = TextAreaModel.New();
        _textArea.SetWidth(34);
        _textArea.SetHeight(4);
        _textArea.SetValue("Streaming string assembly\nZero Console.Write calls");

        _viewport = ViewportModel.New(ViewportModel.WithWidth(34), ViewportModel.WithHeight(4));
        _viewport.SetContent("Line 1: SSH-ready\nLine 2: NativeAOT\nLine 3: Net 11\nLine 4: Charm v2 Parity");

        _tree = TreeModel.New(
            new TreeNode("DotCharm",
                new TreeNode("Harmonica"),
                new TreeNode("Lipgloss"),
                new TreeNode("BubbleTea"),
                new TreeNode("Bubbles")),
            30,
            6);

        _paginator = PaginatorModel.New(PaginatorModel.WithPerPage(2));
        _paginator.SetTotalPages(6);
        _paginator.Type = PaginatorType.Dots;

        _timer = TimerModel.New(TimeSpan.FromSeconds(45));
        _help = HelpModel.New();
    }

    public Cmd? Init() => Tea.Batch(_spinner.Tick, _progress.SetPercent(0.75), _timer.Init());

    public (IModel Model, Cmd? Command) Update(IMsg msg)
    {
        if (msg is KeyPressMsg kp && kp.Matches("q", "ctrl+c"))
        {
            return (this, Tea.Quit);
        }

        var cmds = new List<Cmd?>();
        (_, var c1) = _spinner.Update(msg); cmds.Add(c1);
        (_, var c2) = _progress.Update(msg); cmds.Add(c2);
        (_, var c3) = _timer.Update(msg); cmds.Add(c3);
        (_, var c4) = _list.Update(msg); cmds.Add(c4);
        (_, var c5) = _table.Update(msg); cmds.Add(c5);
        return (this, Tea.Batch([.. cmds]));
    }

    public string RenderSnapshot() => BuildDashboard();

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

    public View View() => new(BuildDashboard()) { AltScreen = true, WindowTitle = "DotCharm.Bubbles Gallery" };

    private string BuildDashboard()
    {
        var card = new Style().Border(L.RoundedBorder()).BorderForeground(L.Color("63")).Padding(0, 1);
        var left = card.Render(_list.View());
        var right = card.Render(string.Join('\n',
            $"{_spinner.View()}  Progress: {_progress.ViewAs(0.75)}",
            $"Timer: {_timer.View()}   Pages: {_paginator.View()}",
            "",
            _input.View(),
            "",
            _table.View()));
        return L.JoinHorizontal(DotCharm.Lipgloss.Position.Top, left, "  ", right) + "\n\n  " +
               _help.ShortHelpView([
                   new KeyBinding(KeyBinding.WithKeys("up", "down"), KeyBinding.WithHelp("↑/↓", "navigate")),
                   new KeyBinding(KeyBinding.WithKeys("q"), KeyBinding.WithHelp("q", "quit")),
               ]);
    }
}
