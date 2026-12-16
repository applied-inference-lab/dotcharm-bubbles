using System.Text.Json;
using DotCharm.Bubbles.Help;
using DotCharm.Bubbles.Key;
using DotCharm.Bubbles.Paginator;
using DotCharm.Bubbles.Progress;
using DotCharm.Bubbles.Spinner;
using DotCharm.Bubbles.Table;
using DotCharm.Bubbles.TextInput;
using DotCharm.Bubbles.Timer;
using DotCharm.Bubbles.Viewport;
using DotCharm.Lipgloss.Ansi;

namespace DotCharm.Bubbles.Tests;

public sealed class GoldenParityTests
{
    private sealed class GoldenKeyMap : IKeyMap
    {
        public IReadOnlyList<KeyBinding> ShortHelp() =>
        [
            new(KeyBinding.WithKeys("up", "k"), KeyBinding.WithHelp("↑/k", "move up")),
            new(KeyBinding.WithKeys("down", "j"), KeyBinding.WithHelp("↓/j", "move down")),
            new(KeyBinding.WithKeys("q"), KeyBinding.WithHelp("q", "quit")),
        ];

        public IReadOnlyList<IReadOnlyList<KeyBinding>> FullHelp() =>
        [
            [
                new(KeyBinding.WithKeys("up", "k"), KeyBinding.WithHelp("↑/k", "move up")),
                new(KeyBinding.WithKeys("down", "j"), KeyBinding.WithHelp("↓/j", "move down")),
            ],
            [
                new(KeyBinding.WithKeys("q"), KeyBinding.WithHelp("q", "quit")),
            ],
        ];
    }

    private static Dictionary<string, string> LoadGolden()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "golden_renders.json");
        var json = File.ReadAllText(path);
        return JsonSerializer.Deserialize<Dictionary<string, string>>(json)
               ?? throw new InvalidOperationException("Failed to deserialize golden_renders.json");
    }

    [Fact]
    public void AllComponents_MatchGoBubblesV2GoldenOutput()
    {
        var golden = LoadGolden();

        var actual = new Dictionary<string, string>
        {
            ["spinner_line"] = SpinnerModel.New(SpinnerModel.WithSpinner(Spinners.Line)).View(),
            ["spinner_dot"] = SpinnerModel.New(SpinnerModel.WithSpinner(Spinners.Dot)).View(),
            ["spinner_minidot"] = SpinnerModel.New(SpinnerModel.WithSpinner(Spinners.MiniDot)).View(),
            ["spinner_jump"] = SpinnerModel.New(SpinnerModel.WithSpinner(Spinners.Jump)).View(),
            ["spinner_pulse"] = SpinnerModel.New(SpinnerModel.WithSpinner(Spinners.Pulse)).View(),
            ["spinner_points"] = SpinnerModel.New(SpinnerModel.WithSpinner(Spinners.Points)).View(),
            ["spinner_globe"] = SpinnerModel.New(SpinnerModel.WithSpinner(Spinners.Globe)).View(),
            ["spinner_moon"] = SpinnerModel.New(SpinnerModel.WithSpinner(Spinners.Moon)).View(),
            ["spinner_monkey"] = SpinnerModel.New(SpinnerModel.WithSpinner(Spinners.Monkey)).View(),
            ["spinner_meter"] = SpinnerModel.New(SpinnerModel.WithSpinner(Spinners.Meter)).View(),
            ["spinner_hamburger"] = SpinnerModel.New(SpinnerModel.WithSpinner(Spinners.Hamburger)).View(),
            ["spinner_ellipsis"] = SpinnerModel.New(SpinnerModel.WithSpinner(Spinners.Ellipsis)).View(),
        };

        var pSolid = ProgressModel.New(ProgressModel.WithWidth(30));
        actual["progress_solid_50"] = pSolid.ViewAs(0.5);

        var pBlend = ProgressModel.New(ProgressModel.WithDefaultBlend(), ProgressModel.WithWidth(30));
        actual["progress_blend_100"] = pBlend.ViewAs(1.0);

        var pg = PaginatorModel.New(PaginatorModel.WithPerPage(3));
        pg.SetTotalPages(10);
        pg.NextPage();
        actual["paginator_arabic"] = pg.View();
        pg.Type = PaginatorType.Dots;
        actual["paginator_dots"] = pg.View();

        var hm = HelpModel.New();
        var km = new GoldenKeyMap();
        actual["help_short"] = hm.View(km);
        hm.ShowAll = true;
        actual["help_full"] = hm.View(km);
        hm.ShowAll = false;
        hm.SetWidth(20);
        actual["help_short_w20"] = hm.View(km);

        var tm = TimerModel.New(TimeSpan.FromSeconds(90));
        actual["timer_90s"] = tm.View();

        var tbl = TableModel.New(
            TableModel.WithColumns([new Column("ID", 4), new Column("Name", 10)]),
            TableModel.WithRows([["1", "Alice"], ["2", "Bob"], ["3", "Charlie"]]),
            TableModel.WithWidth(20),
            TableModel.WithHeight(5),
            TableModel.WithFocused(true));
        actual["table_basic"] = tbl.View();

        var ti = TextInputModel.New();
        ti.Prompt = "> ";
        ti.Placeholder = "Type here";
        actual["textinput_placeholder"] = ti.View();
        ti.SetValue("hello");
        actual["textinput_value"] = ti.View();

        var vp = ViewportModel.New(ViewportModel.WithWidth(20), ViewportModel.WithHeight(3));
        vp.SetContent("Line 1\nLine 2\nLine 3\nLine 4\nLine 5");
        vp.ScrollDown(2);
        actual["viewport_scrolled"] = vp.View();

        foreach (var (key, expectedRaw) in golden)
        {
            Assert.True(actual.TryGetValue(key, out var actualRaw), $"Missing actual render for {key}");
            var expectedPlain = NormalizeLines(AnsiEscape.Strip(expectedRaw));
            var actualPlain = NormalizeLines(AnsiEscape.Strip(actualRaw!));
            Assert.Equal(expectedPlain, actualPlain);
        }
    }

    private static string NormalizeLines(string s)
    {
        var lines = s.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n');
        for (var i = 0; i < lines.Length; i++)
        {
            lines[i] = lines[i].TrimEnd();
        }
        return string.Join('\n', lines).TrimEnd('\n');
    }
}
