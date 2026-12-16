using DotCharm.Bubbles.Progress;
using DotCharm.BubbleTea;

Tea.NewProgram(new ProgressSampleModel()).Run();

file sealed class ProgressSampleModel : IModel
{
    private readonly ProgressModel _progress = ProgressModel.New(
        ProgressModel.WithDefaultBlend(),
        ProgressModel.WithWidth(44));

    public Cmd? Init() => _progress.SetPercent(0.25);

    public (IModel Model, Cmd? Command) Update(IMsg msg)
    {
        if (msg is KeyPressMsg kp)
        {
            if (kp.Matches("q", "ctrl+c")) return (this, Tea.Quit);
            if (kp.Matches("+", "right", "up")) return (this, _progress.IncrPercent(0.25));
            if (kp.Matches("-", "left", "down")) return (this, _progress.DecrPercent(0.25));
        }

        (_, var cmd) = _progress.Update(msg);
        return (this, cmd);
    }

    public View View() => Tea.NewView(
        $"\n  {_progress.View()}\n\n  Press +/- to animate with DotCharm.Harmonica, q to quit.\n");
}
