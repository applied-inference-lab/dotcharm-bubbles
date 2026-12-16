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
using DotCharm.Lipgloss.Ansi;

namespace DotCharm.Bubbles.Tests;

public sealed class ComponentTests
{
    private sealed class SampleKeyMap : IKeyMap
    {
        public KeyBinding Up { get; } = new(KeyBinding.WithKeys("up", "k"), KeyBinding.WithHelp("↑/k", "move up"));
        public KeyBinding Down { get; } = new(KeyBinding.WithKeys("down", "j"), KeyBinding.WithHelp("↓/j", "move down"));
        public KeyBinding Quit { get; } = new(KeyBinding.WithKeys("q"), KeyBinding.WithHelp("q", "quit"));

        public IReadOnlyList<KeyBinding> ShortHelp() => [Up, Down, Quit];
        public IReadOnlyList<IReadOnlyList<KeyBinding>> FullHelp() => [[Up, Down], [Quit]];
    }

    [Fact]
    public void KeyBinding_MatchesAndDisableWork()
    {
        var binding = KeyBinding.New(KeyBinding.WithKeys("k", "up"), KeyBinding.WithHelp("↑/k", "up"));
        Assert.True(binding.Enabled);
        Assert.True(KeyMatcher.Matches(new KeyPressMsg("k", 'k'), binding));
        Assert.False(KeyMatcher.Matches(new KeyPressMsg("j", 'j'), binding));

        binding.SetEnabled(false);
        Assert.False(binding.Enabled);
        Assert.False(KeyMatcher.Matches(new KeyPressMsg("k", 'k'), binding));

        binding.SetEnabled(true);
        binding.Unbind();
        Assert.False(binding.Enabled);
    }

    [Fact]
    public void Help_RendersShortAndFullViewsWithTruncation()
    {
        var help = HelpModel.New();
        var km = new SampleKeyMap();

        var shortView = AnsiEscape.Strip(help.View(km));
        Assert.Contains("↑/k move up", shortView);
        Assert.Contains("q quit", shortView);

        help.ShowAll = true;
        var fullView = AnsiEscape.Strip(help.View(km));
        Assert.Contains("↑/k", fullView);
        Assert.Contains("q", fullView);

        help.ShowAll = false;
        help.SetWidth(20);
        var truncated = AnsiEscape.Strip(help.View(km));
        Assert.True(AnsiEscape.StringWidth(truncated) <= 20);
        Assert.Contains("…", truncated);
    }

    [Fact]
    public void Cursor_ModesAndBlinkToggleWork()
    {
        var cursor = CursorModel.New();
        cursor.SetChar("a");
        Assert.True(cursor.IsBlinked);

        cursor.Focus();
        Assert.False(cursor.IsBlinked);

        cursor.SetMode(CursorMode.Static);
        Assert.Equal(CursorMode.Static, cursor.Mode);
        Assert.False(cursor.IsBlinked);
        Assert.Contains("a", AnsiEscape.Strip(cursor.View()));

        cursor.SetMode(CursorMode.Hide);
        Assert.True(cursor.IsBlinked);
    }

    [Fact]
    public void Spinner_AdvancesFramesOnTick()
    {
        var spinner = SpinnerModel.New(SpinnerModel.WithSpinner(Spinners.Line));
        Assert.Equal("|", AnsiEscape.Strip(spinner.View()));

        var tick = spinner.Tick();
        var (updated, cmd) = spinner.Update(tick);
        Assert.NotNull(cmd);
        Assert.Equal("/", AnsiEscape.Strip(updated.View()));
    }

    [Fact]
    public void Timer_CountsDownAndEmitsTimeout()
    {
        var timer = TimerModel.New(TimeSpan.FromSeconds(2), TimerModel.WithInterval(TimeSpan.FromSeconds(1)));
        Assert.Equal("2s", timer.View());
        Assert.True(timer.Running);
        Assert.False(timer.TimedOut);

        var (t1, _) = timer.Update(new TimerTickMsg(timer.Id, 0, false));
        Assert.Equal("1s", t1.View());

        var (t2, cmd) = t1.Update(new TimerTickMsg(timer.Id, 1, false));
        Assert.True(t2.TimedOut);
        Assert.False(t2.Running);
        Assert.NotNull(cmd);
    }

    [Fact]
    public void Stopwatch_StartsStopsResetsAndFormats()
    {
        var sw = StopwatchModel.New(StopwatchModel.WithInterval(TimeSpan.FromSeconds(1)));
        Assert.False(sw.Running);
        Assert.Equal("0s", sw.View());

        sw.Update(new StopwatchStartStopMsg(sw.Id, true));
        Assert.True(sw.Running);

        sw.Update(new StopwatchResetMsg(sw.Id));
        Assert.Equal("0s", sw.View());

        sw.Update(new StopwatchStartStopMsg(sw.Id, false));
        Assert.False(sw.Running);
    }

    [Fact]
    public void Paginator_NavigatesAndComputesSliceBounds()
    {
        var paginator = PaginatorModel.New(PaginatorModel.WithPerPage(3));
        paginator.SetTotalPages(10);
        Assert.Equal(4, paginator.TotalPages);
        Assert.Equal((0, 3), paginator.GetSliceBounds(10));
        Assert.Equal("1/4", paginator.View());

        paginator.NextPage();
        Assert.Equal((3, 6), paginator.GetSliceBounds(10));
        Assert.Equal("2/4", paginator.View());

        paginator.Type = PaginatorType.Dots;
        Assert.Equal("○•○○", paginator.View());
    }

    [Fact]
    public void Progress_RendersStaticAndAnimatesWithHarmonicaSpring()
    {
        var progress = ProgressModel.New(
            ProgressModel.WithDefaultBlend(),
            ProgressModel.WithWidth(30));

        var view50 = AnsiEscape.Strip(progress.ViewAs(0.5));
        Assert.Contains("50%", view50);
        Assert.Equal(30, AnsiEscape.StringWidth(view50));

        var cmd = progress.SetPercent(1.0);
        Assert.NotNull(cmd);
        Assert.True(progress.IsAnimating);

        // Step the Harmonica spring forward
        for (var i = 0; i < 10; i++)
        {
            var msg = cmd!();
            Assert.NotNull(msg);
            (_, cmd) = progress.Update(msg!);
            if (cmd is null) break;
        }

        Assert.True(progress.Percent > 0.99);
    }

    [Fact]
    public void Viewport_ScrollsAndWrapsContent()
    {
        var vp = ViewportModel.New(ViewportModel.WithWidth(20), ViewportModel.WithHeight(3));
        vp.SetContent("Line 1\nLine 2\nLine 3\nLine 4\nLine 5");
        Assert.True(vp.AtTop);
        Assert.False(vp.AtBottom);

        vp.ScrollDown(2);
        Assert.Equal(2, vp.YOffset);
        Assert.True(vp.AtBottom);
        Assert.Contains("Line 3", AnsiEscape.Strip(vp.View()));
    }

    [Fact]
    public void TextInput_EditsTextValidatesAndSuggests()
    {
        var ti = TextInputModel.New();
        ti.Prompt = "> ";
        ti.ShowSuggestions = true;
        ti.SetSuggestions(["apple", "apricot", "banana"]);
        ti.Validate = s => s.Length < 2 ? new InvalidOperationException("Too short") : null;
        ti.Focus();

        ti.Update(new KeyPressMsg("a", 'a'));
        Assert.NotNull(ti.Error);
        Assert.Equal("a", ti.Value);
        Assert.Equal("apple", ti.CurrentSuggestion);

        ti.Update(new KeyPressMsg("p", 'p'));
        Assert.Null(ti.Error);
        Assert.Equal("apple", ti.CurrentSuggestion);

        ti.Update(new KeyPressMsg("", KeyCode.Down));
        Assert.Equal("apricot", ti.CurrentSuggestion);

        ti.Update(new KeyPressMsg("", KeyCode.Tab));
        Assert.Equal("apricot", ti.Value);
    }

    [Fact]
    public void TextArea_SupportsMultilineEditing()
    {
        var ta = TextAreaModel.New();
        ta.SetWidth(30);
        ta.SetHeight(4);
        ta.Focus();

        ta.Update(new PasteMsg("Hello\nWorld"));
        Assert.Equal(2, ta.LineCount);
        Assert.Equal("Hello\nWorld", ta.Value);

        var view = AnsiEscape.Strip(ta.View());
        Assert.Contains("Hello", view);
        Assert.Contains("World", view);
    }

    [Fact]
    public void Table_SelectsAndScrollsRows()
    {
        var table = TableModel.New(
            TableModel.WithColumns([new Column("ID", 4), new Column("Name", 10)]),
            TableModel.WithRows([
                ["1", "Alice"],
                ["2", "Bob"],
                ["3", "Charlie"],
            ]),
            TableModel.WithHeight(5),
            TableModel.WithFocused(true));

        Assert.Equal(["1", "Alice"], table.SelectedRow());
        table.Update(new KeyPressMsg("", KeyCode.Down));
        Assert.Equal(["2", "Bob"], table.SelectedRow());

        var view = AnsiEscape.Strip(table.View());
        Assert.Contains("ID", view);
        Assert.Contains("Bob", view);
    }

    [Fact]
    public void List_NavigatesAndFiltersItems()
    {
        var list = ListModel.New(
            [
                new SimpleItem("Alpha", "First item"),
                new SimpleItem("Beta", "Second item"),
                new SimpleItem("Gamma", "Third item"),
            ],
            new DefaultDelegate(),
            40,
            15);

        Assert.Equal("Alpha", ((SimpleItem)list.SelectedItem()!).ItemTitle);
        list.Update(new KeyPressMsg("", KeyCode.Down));
        Assert.Equal("Beta", ((SimpleItem)list.SelectedItem()!).ItemTitle);

        list.Update(new KeyPressMsg("/", '/'));
        Assert.Equal(FilterState.Filtering, list.FilterState);
        list.Update(new KeyPressMsg("g", 'g'));
        list.Update(new KeyPressMsg("", KeyCode.Enter));
        Assert.Equal(FilterState.FilterApplied, list.FilterState);
        Assert.Single(list.VisibleItems);
        Assert.Equal("Gamma", ((SimpleItem)list.SelectedItem()!).ItemTitle);
    }

    [Fact]
    public void FilePicker_ListsDirectoryEntries()
    {
        var fp = FilePickerModel.New();
        fp.CurrentDirectory = AppContext.BaseDirectory;
        var cmd = fp.Init();
        Assert.NotNull(cmd);

        var msg = cmd!();
        Assert.NotNull(msg);
        fp.Update(msg!);
        var view = AnsiEscape.Strip(fp.View());
        Assert.NotEmpty(view);
    }

    [Fact]
    public void Tree_NavigatesAndTogglesNodes()
    {
        var root = new TreeNode("root",
            new TreeNode("src", new TreeNode("Program.cs")),
            new TreeNode("README.md"));
        var tree = TreeModel.New(root, 40, 10);

        tree.Update(new KeyPressMsg("", KeyCode.Down));
        Assert.Equal("src", tree.SelectedNode?.Value);
        Assert.True(tree.SelectedNode?.IsOpen);

        tree.Update(new KeyPressMsg("", KeyCode.Enter));
        Assert.False(tree.SelectedNode?.IsOpen);

        var view = AnsiEscape.Strip(tree.View());
        Assert.Contains("root", view);
        Assert.Contains("src", view);
    }

    private sealed class HeadlessTextInputApp : IModel
    {
        private TextInputModel _input = TextInputModel.New();

        public HeadlessTextInputApp()
        {
            _input.Prompt = "Name: ";
            _input.Focus();
        }

        public string Result => _input.Value;

        public Cmd? Init() => null;

        public (IModel Model, Cmd? Command) Update(IMsg msg)
        {
            if (msg is KeyPressMsg kp && kp.Matches("enter"))
            {
                return (this, Tea.Quit);
            }
            (_, var cmd) = _input.Update(msg);
            return (this, cmd);
        }

        public View View() => Tea.NewView(_input.View());
    }

    [Fact]
    public void BubbleTea_HeadlessProgramDrivesBubblesComponent()
    {
        using var input = new MemoryStream("Ada\r"u8.ToArray());
        using var output = new StringWriter();

        var program = Tea.NewProgram(
            new HeadlessTextInputApp(),
            ProgramOptions.WithInput(input),
            ProgramOptions.WithOutput(output),
            ProgramOptions.WithWindowSize(80, 24),
            ProgramOptions.WithoutSignalHandler());

        var final = Assert.IsType<HeadlessTextInputApp>(program.Run());
        Assert.Equal("Ada", final.Result);
        Assert.Contains("Name:", AnsiEscape.Strip(output.ToString()));
    }
}
