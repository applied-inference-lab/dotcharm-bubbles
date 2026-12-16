using DotCharm.Bubbles.TextInput;
using DotCharm.BubbleTea;

Tea.NewProgram(new TextInputSampleModel()).Run();

file sealed class TextInputSampleModel : IModel
{
    private readonly TextInputModel _input;
    private string? _submitted;

    public TextInputSampleModel()
    {
        _input = TextInputModel.New();
        _input.Prompt = "Framework > ";
        _input.Placeholder = "DotCharm.Bubbles";
        _input.ShowSuggestions = true;
        _input.SetSuggestions(["DotCharm.Bubbles", "DotCharm.BubbleTea", "DotCharm.Lipgloss", "DotCharm.Harmonica"]);
        _input.Width = 40;
    }

    public Cmd? Init() => _input.Focus();

    public (IModel Model, Cmd? Command) Update(IMsg msg)
    {
        if (msg is KeyPressMsg kp)
        {
            if (kp.Matches("ctrl+c", "esc")) return (this, Tea.Quit);
            if (kp.Matches("enter"))
            {
                _submitted = _input.Value;
                return (this, Tea.Quit);
            }
        }

        (_, var cmd) = _input.Update(msg);
        return (this, cmd);
    }

    public View View() => _submitted is not null
        ? Tea.NewView($"Selected: {_submitted}\n")
        : Tea.NewView($"\n  {_input.View()}\n\n  Type 'Dot' for suggestions • ↑/↓: cycle • Tab: accept • Enter: submit • Esc: quit.\n");
}
