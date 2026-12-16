using System.Text;
using DotCharm.Bubbles.Key;
using DotCharm.BubbleTea;
using DotCharm.Lipgloss;
using L = DotCharm.Lipgloss.Lipgloss;

namespace DotCharm.Bubbles.Help;

/// <summary>
/// Map of keybindings used to generate short and full help views.
/// </summary>
public interface IKeyMap
{
    IReadOnlyList<KeyBinding> ShortHelp();
    IReadOnlyList<IReadOnlyList<KeyBinding>> FullHelp();
}

/// <summary>
/// Style definitions for the Help component.
/// </summary>
public sealed class HelpStyles
{
    public Style Ellipsis { get; set; } = new();
    public Style ShortKey { get; set; } = new();
    public Style ShortDesc { get; set; } = new();
    public Style ShortSeparator { get; set; } = new();
    public Style FullKey { get; set; } = new();
    public Style FullDesc { get; set; } = new();
    public Style FullSeparator { get; set; } = new();

    public static HelpStyles DefaultStyles(bool isDark)
    {
        var lightDark = L.LightDark(isDark);
        var keyStyle = new Style().Foreground(lightDark(L.Color("#909090"), L.Color("#626262")));
        var descStyle = new Style().Foreground(lightDark(L.Color("#B2B2B2"), L.Color("#4A4A4A")));
        var sepStyle = new Style().Foreground(lightDark(L.Color("#DADADA"), L.Color("#3C3C3C")));

        return new HelpStyles
        {
            ShortKey = keyStyle,
            ShortDesc = descStyle,
            ShortSeparator = sepStyle,
            Ellipsis = sepStyle,
            FullKey = keyStyle,
            FullDesc = descStyle,
            FullSeparator = sepStyle,
        };
    }

    public static HelpStyles DefaultDarkStyles() => DefaultStyles(true);

    public static HelpStyles DefaultLightStyles() => DefaultStyles(false);
}

/// <summary>
/// Renders short (single-line) and full (multi-column) keybinding help views.
/// </summary>
public sealed class HelpModel
{
    public bool ShowAll { get; set; }
    public string ShortSeparator { get; set; } = " • ";
    public string FullSeparator { get; set; } = "    ";
    public string Ellipsis { get; set; } = "…";
    public HelpStyles Styles { get; set; } = HelpStyles.DefaultDarkStyles();
    public int Width { get; set; }

    public static HelpModel New() => new();

    public void SetWidth(int width) => Width = width;

    public (HelpModel Model, Cmd? Command) Update(IMsg _) => (this, null);

    public string View(IKeyMap keyMap) =>
        ShowAll ? FullHelpView(keyMap.FullHelp()) : ShortHelpView(keyMap.ShortHelp());

    public string ShortHelpView(IReadOnlyList<KeyBinding> bindings)
    {
        if (bindings.Count == 0)
        {
            return string.Empty;
        }

        var sb = new StringBuilder();
        var totalWidth = 0;
        var separator = Styles.ShortSeparator.Inline(true).Render(ShortSeparator);

        for (var i = 0; i < bindings.Count; i++)
        {
            var kb = bindings[i];
            if (!kb.Enabled)
            {
                continue;
            }

            var sep = totalWidth > 0 ? separator : string.Empty;
            var item = sep +
                       Styles.ShortKey.Inline(true).Render(kb.Help.Key) + " " +
                       Styles.ShortDesc.Inline(true).Render(kb.Help.Desc);
            var w = L.Width(item);

            if (!ShouldAddItem(totalWidth, w, out var tail))
            {
                if (!string.IsNullOrEmpty(tail))
                {
                    sb.Append(tail);
                }
                break;
            }

            totalWidth += w;
            sb.Append(item);
        }

        return sb.ToString();
    }

    public string FullHelpView(IReadOnlyList<IReadOnlyList<KeyBinding>> groups)
    {
        if (groups.Count == 0)
        {
            return string.Empty;
        }

        var columns = new List<string>();
        var totalWidth = 0;

        foreach (var group in groups)
        {
            if (!ShouldRenderColumn(group))
            {
                continue;
            }

            var keys = new List<string>();
            var descriptions = new List<string>();

            foreach (var kb in group)
            {
                if (!kb.Enabled)
                {
                    continue;
                }
                keys.Add(kb.Help.Key);
                descriptions.Add(kb.Help.Desc);
            }

            var sep = string.Empty;
            if (totalWidth > 0)
            {
                var sepWidth = L.Width(FullSeparator);
                var sepLines = new string[keys.Count];
                sepLines[0] = FullSeparator;
                var blank = new string(' ', sepWidth);
                for (var j = 1; j < sepLines.Length; j++)
                {
                    sepLines[j] = blank;
                }
                sep = Styles.FullSeparator.Render(string.Join('\n', sepLines));
            }

            var col = L.JoinHorizontal(
                DotCharm.Lipgloss.Position.Top,
                sep,
                Styles.FullKey.Render(string.Join('\n', keys)),
                " ",
                Styles.FullDesc.Render(string.Join('\n', descriptions)));

            var w = L.Width(col);
            if (!ShouldAddItem(totalWidth, w, out var tail))
            {
                if (!string.IsNullOrEmpty(tail))
                {
                    columns.Add(tail);
                }
                break;
            }

            totalWidth += w;
            columns.Add(col);
        }

        return L.JoinHorizontal(DotCharm.Lipgloss.Position.Top, [.. columns]);
    }

    private bool ShouldAddItem(int totalWidth, int itemWidth, out string tail)
    {
        if (Width <= 0 || totalWidth + itemWidth <= Width)
        {
            tail = string.Empty;
            return true;
        }

        var candidateTail = " " + Styles.Ellipsis.Inline(true).Render(Ellipsis);
        tail = totalWidth + L.Width(candidateTail) < Width ? candidateTail : string.Empty;
        return false;
    }

    private static bool ShouldRenderColumn(IReadOnlyList<KeyBinding> group)
    {
        foreach (var kb in group)
        {
            if (kb.Enabled)
            {
                return true;
            }
        }
        return false;
    }
}
