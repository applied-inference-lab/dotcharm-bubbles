using System.Text;
using DotCharm.Bubbles.Help;
using DotCharm.Bubbles.Key;
using DotCharm.Bubbles.Viewport;
using DotCharm.BubbleTea;
using DotCharm.Lipgloss;
using L = DotCharm.Lipgloss.Lipgloss;

namespace DotCharm.Bubbles.Tree;

public sealed class TreeNode
{
    public string Value { get; set; }
    public List<TreeNode> Children { get; } = [];
    public bool IsOpen { get; set; } = true;

    public TreeNode(string value, params TreeNode[] children)
    {
        Value = value;
        Children.AddRange(children);
    }

    public TreeNode Add(params TreeNode[] children)
    {
        Children.AddRange(children);
        return this;
    }

    public TreeNode Open()
    {
        IsOpen = true;
        return this;
    }

    public TreeNode Close()
    {
        IsOpen = false;
        return this;
    }

    public TreeNode Toggle()
    {
        IsOpen = !IsOpen;
        return this;
    }
}

public sealed class TreeKeyMap : IKeyMap
{
    public KeyBinding Down { get; set; } = new(KeyBinding.WithKeys("down", "j", "ctrl+n"), KeyBinding.WithHelp("↓/j", "down"));
    public KeyBinding Up { get; set; } = new(KeyBinding.WithKeys("up", "k", "ctrl+p"), KeyBinding.WithHelp("↑/k", "up"));
    public KeyBinding PageDown { get; set; } = new(KeyBinding.WithKeys("pgdown", "space", "f"), KeyBinding.WithHelp("f/pgdn", "page down"));
    public KeyBinding PageUp { get; set; } = new(KeyBinding.WithKeys("pgup", "b"), KeyBinding.WithHelp("b/pgup", "page up"));
    public KeyBinding GoToTop { get; set; } = new(KeyBinding.WithKeys("g", "home"), KeyBinding.WithHelp("g", "top"));
    public KeyBinding GoToBottom { get; set; } = new(KeyBinding.WithKeys("G", "shift+g", "end"), KeyBinding.WithHelp("G", "bottom"));
    public KeyBinding Toggle { get; set; } = new(KeyBinding.WithKeys("enter"), KeyBinding.WithHelp("⏎", "toggle"));
    public KeyBinding Open { get; set; } = new(KeyBinding.WithKeys("l", "right"), KeyBinding.WithHelp("→/l", "open"));
    public KeyBinding Close { get; set; } = new(KeyBinding.WithKeys("h", "left"), KeyBinding.WithHelp("←/h", "close"));
    public KeyBinding ShowFullHelp { get; set; } = new(KeyBinding.WithKeys("?"), KeyBinding.WithHelp("?", "more"));

    public static TreeKeyMap DefaultKeyMap() => new();

    public IReadOnlyList<KeyBinding> ShortHelp() => [Up, Down, Toggle, Open, Close, ShowFullHelp];

    public IReadOnlyList<IReadOnlyList<KeyBinding>> FullHelp() =>
    [
        [Up, Down, PageUp, PageDown],
        [GoToTop, GoToBottom, Toggle, Open, Close],
    ];
}

public sealed class TreeStyles
{
    public Style Selected { get; set; } = new();
    public Style Normal { get; set; } = new();
    public Style Enumerator { get; set; } = new();
    public Style Indicator { get; set; } = new();

    public static TreeStyles DefaultStyles() => new()
    {
        Selected = new Style().Bold(true).Foreground(L.Color("212")),
        Normal = new Style(),
        Enumerator = new Style().Foreground(L.Color("240")),
        Indicator = new Style().Foreground(L.Color("99")),
    };
}

/// <summary>
/// Interactive collapsible tree view component.
/// </summary>
public sealed class TreeModel
{
    private readonly TreeNode _root;
    private readonly ViewportModel _viewport;
    private int _cursor;
    private bool _showHelp = true;

    public TreeKeyMap KeyMap { get; set; } = TreeKeyMap.DefaultKeyMap();
    public HelpModel Help { get; set; } = HelpModel.New();
    public TreeStyles Styles { get; set; } = TreeStyles.DefaultStyles();
    public string OpenCharacter { get; set; } = "▼";
    public string ClosedCharacter { get; set; } = "▶";
    public string CursorCharacter { get; set; } = "> ";

    public TreeModel(TreeNode root, int width = 40, int height = 12)
    {
        _root = root;
        _viewport = ViewportModel.New(ViewportModel.WithWidth(width), ViewportModel.WithHeight(height));
        Help.SetWidth(width);
        RefreshViewport();
    }

    public static TreeModel New(TreeNode root, int width = 40, int height = 12) => new(root, width, height);

    public TreeNode? SelectedNode
    {
        get
        {
            var flat = FlattenVisible();
            return _cursor >= 0 && _cursor < flat.Count ? flat[_cursor].Node : null;
        }
    }

    public (TreeModel Model, Cmd? Command) Update(IMsg msg)
    {
        var flat = FlattenVisible();
        if (msg is KeyPressMsg kp)
        {
            if (KeyMatcher.Matches(kp, KeyMap.Down))
            {
                _cursor = Math.Min(Math.Max(0, flat.Count - 1), _cursor + 1);
            }
            else if (KeyMatcher.Matches(kp, KeyMap.Up))
            {
                _cursor = Math.Max(0, _cursor - 1);
            }
            else if (KeyMatcher.Matches(kp, KeyMap.GoToTop))
            {
                _cursor = 0;
            }
            else if (KeyMatcher.Matches(kp, KeyMap.GoToBottom))
            {
                _cursor = Math.Max(0, flat.Count - 1);
            }
            else if (KeyMatcher.Matches(kp, KeyMap.Toggle) && SelectedNode is { Children.Count: > 0 } toggleNode)
            {
                toggleNode.Toggle();
            }
            else if (KeyMatcher.Matches(kp, KeyMap.Open) && SelectedNode is { Children.Count: > 0 } openNode)
            {
                openNode.Open();
            }
            else if (KeyMatcher.Matches(kp, KeyMap.Close) && SelectedNode is { Children.Count: > 0 } closeNode)
            {
                closeNode.Close();
            }
            else if (KeyMatcher.Matches(kp, KeyMap.ShowFullHelp))
            {
                Help.ShowAll = !Help.ShowAll;
            }
        }

        RefreshViewport();
        return (this, null);
    }

    public string View()
    {
        if (!_showHelp)
        {
            return _viewport.View();
        }
        return _viewport.View() + "\n" + Help.View(KeyMap);
    }

    private void RefreshViewport()
    {
        var flat = FlattenVisible();
        _cursor = Math.Clamp(_cursor, 0, Math.Max(0, flat.Count - 1));

        var lines = new List<string>(flat.Count);
        for (var i = 0; i < flat.Count; i++)
        {
            var (node, prefix) = flat[i];
            var isSelected = i == _cursor;
            var cursor = isSelected ? CursorCharacter : new string(' ', CursorCharacter.Length);
            var indicator = node.Children.Count > 0
                ? Styles.Indicator.Render((node.IsOpen ? OpenCharacter : ClosedCharacter) + " ")
                : string.Empty;
            var label = (isSelected ? Styles.Selected : Styles.Normal).Render(node.Value);
            lines.Add(cursor + Styles.Enumerator.Render(prefix) + indicator + label);
        }

        _viewport.SetContentLines(lines);
        if (_cursor < _viewport.YOffset)
        {
            _viewport.SetYOffset(_cursor);
        }
        else if (_viewport.Height > 0 && _cursor >= _viewport.YOffset + _viewport.Height)
        {
            _viewport.SetYOffset(_cursor - _viewport.Height + 1);
        }
    }

    private List<(TreeNode Node, string Prefix)> FlattenVisible()
    {
        var result = new List<(TreeNode, string)>();
        result.Add((_root, string.Empty));
        if (_root.IsOpen)
        {
            for (var i = 0; i < _root.Children.Count; i++)
            {
                FlattenChild(_root.Children[i], string.Empty, i == _root.Children.Count - 1, result);
            }
        }
        return result;
    }

    private static void FlattenChild(TreeNode node, string indent, bool isLast, List<(TreeNode, string)> result)
    {
        var branch = isLast ? "└── " : "├── ";
        result.Add((node, indent + branch));
        if (!node.IsOpen || node.Children.Count == 0)
        {
            return;
        }

        var nextIndent = indent + (isLast ? "    " : "│   ");
        for (var i = 0; i < node.Children.Count; i++)
        {
            FlattenChild(node.Children[i], nextIndent, i == node.Children.Count - 1, result);
        }
    }
}
