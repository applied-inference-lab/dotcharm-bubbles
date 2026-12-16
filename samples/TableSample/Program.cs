using DotCharm.Bubbles.Table;
using DotCharm.BubbleTea;
using DotCharm.Lipgloss;
using L = DotCharm.Lipgloss.Lipgloss;

Tea.NewProgram(new TableSampleModel()).Run();

file sealed class TableSampleModel : IModel
{
    private readonly TableModel _table;

    public TableSampleModel()
    {
        _table = TableModel.New(
            TableModel.WithColumns([
                new Column("Package", 20),
                new Column("Version", 10),
                new Column("Role", 28),
            ]),
            TableModel.WithRows([
                ["DotCharm.Harmonica", "1.0.0", "Spring & projectile physics"],
                ["DotCharm.Lipgloss", "1.0.1", "Styling, layout & borders"],
                ["DotCharm.BubbleTea", "1.0.0", "Elm-architecture TUI runtime"],
                ["DotCharm.Bubbles", "1.0.0", "Reusable TUI components"],
            ]),
            TableModel.WithFocused(true),
            TableModel.WithHeight(7));
    }

    public Cmd? Init() => null;

    public (IModel Model, Cmd? Command) Update(IMsg msg)
    {
        if (msg is KeyPressMsg kp && kp.Matches("q", "ctrl+c"))
        {
            return (this, Tea.Quit);
        }
        _table.Update(msg);
        return (this, null);
    }

    public View View()
    {
        var box = new Style()
            .Border(L.RoundedBorder())
            .BorderForeground(L.Color("240"))
            .Render(_table.View());
        var selected = _table.SelectedRow();
        var status = selected is not null ? $"Selected: {selected[0]} ({selected[1]})" : "";
        return Tea.NewView($"\n{box}\n\n{status}\n{_table.HelpView()}\n");
    }
}
