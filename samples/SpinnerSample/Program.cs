using DotCharm.Bubbles.Spinner;
using DotCharm.BubbleTea;
using DotCharm.Lipgloss;
using L = DotCharm.Lipgloss.Lipgloss;

Tea.NewProgram(new SpinnerSampleModel()).Run();

file sealed class SpinnerSampleModel : IModel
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

    private int _index;
    private SpinnerModel _spinner = SpinnerModel.New(
        SpinnerModel.WithSpinner(Spinners.Dot),
        SpinnerModel.WithStyle(new Style().Foreground(L.Color("205"))));

    public Cmd? Init() => _spinner.Tick;

    public (IModel Model, Cmd? Command) Update(IMsg msg)
    {
        if (msg is KeyPressMsg kp)
        {
            if (kp.Matches("q", "esc", "ctrl+c"))
            {
                return (this, Tea.Quit);
            }
            if (kp.Matches("right", "l", "n"))
            {
                _index = (_index + 1) % Presets.Length;
                _spinner.Spinner = Presets[_index].Preset;
                return (this, _spinner.Tick);
            }
            if (kp.Matches("left", "h", "p"))
            {
                _index = (_index - 1 + Presets.Length) % Presets.Length;
                _spinner.Spinner = Presets[_index].Preset;
                return (this, _spinner.Tick);
            }
        }

        (_, var cmd) = _spinner.Update(msg);
        return (this, cmd);
    }

    public View View() => Tea.NewView(
        $"\n  {_spinner.View()}  Loading with {Presets[_index].Name}...\n\n  Press ←/→ to switch spinner, q to quit.\n");
}
