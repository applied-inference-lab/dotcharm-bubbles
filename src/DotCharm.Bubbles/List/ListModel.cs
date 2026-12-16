using System.Globalization;
using System.Text;
using DotCharm.Bubbles.Help;
using DotCharm.Bubbles.Key;
using DotCharm.Bubbles.Paginator;
using DotCharm.Bubbles.Spinner;
using DotCharm.Bubbles.TextInput;
using DotCharm.BubbleTea;
using DotCharm.Lipgloss;
using DotCharm.Lipgloss.Ansi;
using L = DotCharm.Lipgloss.Lipgloss;

namespace DotCharm.Bubbles.List;

public interface IItem
{
    string FilterValue();
}

public interface IDefaultItem : IItem
{
    string Title();
    string Description();
}

public sealed record SimpleItem(string ItemTitle, string ItemDescription = "") : IDefaultItem
{
    public string FilterValue() => ItemTitle;
    public string Title() => ItemTitle;
    public string Description() => ItemDescription;
}

public interface IItemDelegate
{
    int Height { get; }
    int Spacing { get; }
    void Render(StringBuilder sb, ListModel list, int index, IItem item);
    Cmd? Update(IMsg msg, ListModel list);
}

public enum FilterState
{
    Unfiltered = 0,
    Filtering = 1,
    FilterApplied = 2,
}

public sealed class DefaultItemStyles
{
    public Style NormalTitle { get; set; } = new();
    public Style NormalDesc { get; set; } = new();
    public Style SelectedTitle { get; set; } = new();
    public Style SelectedDesc { get; set; } = new();
    public Style DimmedTitle { get; set; } = new();
    public Style DimmedDesc { get; set; } = new();
    public Style FilterMatch { get; set; } = new();

    public static DefaultItemStyles DefaultStyles(bool isDark = true)
    {
        var lightDark = L.LightDark(isDark);
        return new DefaultItemStyles
        {
            NormalTitle = new Style().Foreground(lightDark(L.Color("#1a1a1a"), L.Color("#dddddd"))).Padding(0, 0, 0, 2),
            NormalDesc = new Style().Foreground(lightDark(L.Color("#A49FA5"), L.Color("#777777"))).Padding(0, 0, 0, 2),
            SelectedTitle = new Style()
                .Border(L.NormalBorder(), false, false, false, true)
                .BorderForeground(lightDark(L.Color("#F793FF"), L.Color("#AD58B4")))
                .Foreground(lightDark(L.Color("#EE6FF8"), L.Color("#EE6FF8")))
                .Padding(0, 0, 0, 1),
            SelectedDesc = new Style()
                .Border(L.NormalBorder(), false, false, false, true)
                .BorderForeground(lightDark(L.Color("#F793FF"), L.Color("#AD58B4")))
                .Foreground(lightDark(L.Color("#F793FF"), L.Color("#AD58B4")))
                .Padding(0, 0, 0, 1),
            DimmedTitle = new Style().Foreground(lightDark(L.Color("#A49FA5"), L.Color("#777777"))).Padding(0, 0, 0, 2),
            DimmedDesc = new Style().Foreground(lightDark(L.Color("#C2B8C2"), L.Color("#4D4D4D"))).Padding(0, 0, 0, 2),
            FilterMatch = new Style().Underline(true),
        };
    }
}

public sealed class DefaultDelegate : IItemDelegate
{
    public bool ShowDescription { get; set; } = true;
    public DefaultItemStyles Styles { get; set; } = DefaultItemStyles.DefaultStyles();
    public Func<IMsg, ListModel, Cmd?>? UpdateFunc { get; set; }

    public int Height => ShowDescription ? 2 : 1;
    public int Spacing => 1;

    public Cmd? Update(IMsg msg, ListModel list) => UpdateFunc?.Invoke(msg, list);

    public void Render(StringBuilder sb, ListModel list, int index, IItem item)
    {
        var title = item is IDefaultItem def ? def.Title() : item.FilterValue();
        var desc = item is IDefaultItem def2 ? def2.Description() : string.Empty;

        var maxWidth = Math.Max(1, list.Width - Styles.NormalTitle.GetHorizontalPadding());
        title = AnsiEscape.Truncate(title, maxWidth, "…");

        var isSelected = index == list.Index && list.FilterState != FilterState.Filtering;
        var isDimmed = list.FilterState == FilterState.Filtering;

        var titleStyle = isDimmed ? Styles.DimmedTitle : isSelected ? Styles.SelectedTitle : Styles.NormalTitle;
        var descStyle = isDimmed ? Styles.DimmedDesc : isSelected ? Styles.SelectedDesc : Styles.NormalDesc;

        sb.Append(titleStyle.Render(title));
        if (ShowDescription)
        {
            desc = AnsiEscape.Truncate(desc, maxWidth, "…");
            sb.Append('\n').Append(descStyle.Render(desc));
        }
    }
}

public sealed class ListKeyMap : IKeyMap
{
    public KeyBinding CursorUp { get; set; } = new(KeyBinding.WithKeys("up", "k"), KeyBinding.WithHelp("↑/k", "up"));
    public KeyBinding CursorDown { get; set; } = new(KeyBinding.WithKeys("down", "j"), KeyBinding.WithHelp("↓/j", "down"));
    public KeyBinding NextPage { get; set; } = new(KeyBinding.WithKeys("right", "l", "pgdown", "f", "d"), KeyBinding.WithHelp("→/l/pgdn", "next page"));
    public KeyBinding PrevPage { get; set; } = new(KeyBinding.WithKeys("left", "h", "pgup", "b", "u"), KeyBinding.WithHelp("←/h/pgup", "prev page"));
    public KeyBinding GoToStart { get; set; } = new(KeyBinding.WithKeys("home", "g"), KeyBinding.WithHelp("g/home", "go to start"));
    public KeyBinding GoToEnd { get; set; } = new(KeyBinding.WithKeys("end", "G"), KeyBinding.WithHelp("G/end", "go to end"));
    public KeyBinding Filter { get; set; } = new(KeyBinding.WithKeys("/"), KeyBinding.WithHelp("/", "filter"));
    public KeyBinding ClearFilter { get; set; } = new(KeyBinding.WithKeys("esc"), KeyBinding.WithHelp("esc", "clear filter"));
    public KeyBinding CancelWhileFiltering { get; set; } = new(KeyBinding.WithKeys("esc"), KeyBinding.WithHelp("esc", "cancel"));
    public KeyBinding AcceptWhileFiltering { get; set; } = new(KeyBinding.WithKeys("enter", "tab", "shift+tab", "ctrl+k", "up", "ctrl+p", "ctrl+j", "down", "ctrl+n"), KeyBinding.WithHelp("enter", "apply filter"));
    public KeyBinding ShowFullHelp { get; set; } = new(KeyBinding.WithKeys("?"), KeyBinding.WithHelp("?", "more"));
    public KeyBinding CloseFullHelp { get; set; } = new(KeyBinding.WithKeys("?"), KeyBinding.WithHelp("?", "close help"));
    public KeyBinding Quit { get; set; } = new(KeyBinding.WithKeys("q", "esc"), KeyBinding.WithHelp("q", "quit"));

    public static ListKeyMap DefaultKeyMap() => new();

    public IReadOnlyList<KeyBinding> ShortHelp() => [CursorUp, CursorDown, Filter, Quit, ShowFullHelp];

    public IReadOnlyList<IReadOnlyList<KeyBinding>> FullHelp() =>
    [
        [CursorUp, CursorDown, NextPage, PrevPage],
        [GoToStart, GoToEnd, Filter, ClearFilter],
        [Quit, CloseFullHelp],
    ];
}

public sealed class ListStyles
{
    public Style TitleBar { get; set; } = new();
    public Style Title { get; set; } = new();
    public Style Spinner { get; set; } = new();
    public Style FilterPrompt { get; set; } = new();
    public Style FilterCursor { get; set; } = new();
    public Style StatusBar { get; set; } = new();
    public Style StatusEmpty { get; set; } = new();
    public Style StatusBarActiveFilter { get; set; } = new();
    public Style StatusBarFilterCount { get; set; } = new();
    public Style NoItems { get; set; } = new();
    public Style PaginationStyle { get; set; } = new();
    public Style HelpStyle { get; set; } = new();

    public static ListStyles DefaultStyles(bool isDark = true)
    {
        var lightDark = L.LightDark(isDark);
        return new ListStyles
        {
            TitleBar = new Style().Padding(0, 0, 1, 2),
            Title = new Style().Background(L.Color("62")).Foreground(L.Color("230")).Padding(0, 1),
            Spinner = new Style().Foreground(L.Color("69")),
            FilterPrompt = new Style().Foreground(L.Color("69")),
            FilterCursor = new Style().Foreground(L.Color("212")),
            StatusBar = new Style().Foreground(lightDark(L.Color("#A49FA5"), L.Color("#777777"))).Padding(0, 0, 1, 2),
            StatusEmpty = new Style().Foreground(lightDark(L.Color("#A49FA5"), L.Color("#777777"))),
            StatusBarActiveFilter = new Style().Foreground(lightDark(L.Color("#1a1a1a"), L.Color("#dddddd"))),
            StatusBarFilterCount = new Style().Foreground(lightDark(L.Color("#A49FA5"), L.Color("#777777"))),
            NoItems = new Style().Foreground(lightDark(L.Color("#A49FA5"), L.Color("#777777"))),
            PaginationStyle = new Style().PaddingLeft(2),
            HelpStyle = new Style().Padding(1, 0, 0, 2),
        };
    }
}

/// <summary>
/// Paginated, filterable list component integrating Spinner, Paginator, TextInput, and Help.
/// </summary>
public sealed class ListModel
{
    private List<IItem> _items;
    private List<int> _filteredIndices = [];
    private IItemDelegate _delegate;
    private int _width;
    private int _height;
    private int _index;
    private string _statusMessage = string.Empty;

    public string Title { get; set; } = "List";
    public bool ShowTitle { get; set; } = true;
    public bool ShowFilter { get; set; } = true;
    public bool ShowStatusBar { get; set; } = true;
    public bool ShowPagination { get; set; } = true;
    public bool ShowHelp { get; set; } = true;
    public bool FilteringEnabled { get; set; } = true;
    public bool InfiniteScrolling { get; set; }
    public string ItemNameSingular { get; set; } = "item";
    public string ItemNamePlural { get; set; } = "items";

    public FilterState FilterState { get; private set; } = FilterState.Unfiltered;
    public TextInputModel FilterInput { get; }
    public PaginatorModel Paginator { get; }
    public SpinnerModel Spinner { get; }
    public HelpModel Help { get; }
    public ListKeyMap KeyMap { get; set; } = ListKeyMap.DefaultKeyMap();
    public ListStyles Styles { get; set; } = ListStyles.DefaultStyles();

    public int Width => _width;
    public int Height => _height;
    public int Index => _index;
    public IReadOnlyList<IItem> Items => _items;
    public IReadOnlyList<IItem> VisibleItems =>
        FilterState == FilterState.Unfiltered
            ? _items
            : _filteredIndices.Select(i => _items[i]).ToList();

    public ListModel(IEnumerable<IItem> items, IItemDelegate? itemDelegate, int width, int height)
    {
        _items = [.. items];
        _delegate = itemDelegate ?? new DefaultDelegate();
        _width = width;
        _height = height;

        FilterInput = TextInputModel.New();
        FilterInput.Prompt = "Filter: ";

        Paginator = PaginatorModel.New();
        Paginator.Type = PaginatorType.Dots;

        Spinner = SpinnerModel.New(SpinnerModel.WithSpinner(Spinners.MiniDot));
        Help = HelpModel.New();

        UpdatePagination();
    }

    public static ListModel New(IEnumerable<IItem> items, IItemDelegate? itemDelegate, int width, int height) =>
        new(items, itemDelegate, width, height);

    public IItem? SelectedItem()
    {
        var visible = VisibleItems;
        return _index >= 0 && _index < visible.Count ? visible[_index] : null;
    }

    public void SetSize(int width, int height)
    {
        _width = width;
        _height = height;
        Help.SetWidth(width);
        UpdatePagination();
    }

    public void SetItems(IEnumerable<IItem> items)
    {
        _items = [.. items];
        ResetFilter();
        UpdatePagination();
    }

    public void Select(int index)
    {
        var visible = VisibleItems;
        if (visible.Count == 0)
        {
            _index = 0;
            return;
        }
        _index = Math.Clamp(index, 0, visible.Count - 1);
        Paginator.Page = _index / Math.Max(1, Paginator.PerPage);
    }

    public void CursorUp()
    {
        var count = VisibleItems.Count;
        if (count == 0) return;
        if (_index > 0) _index--;
        else if (InfiniteScrolling) _index = count - 1;
        Paginator.Page = _index / Math.Max(1, Paginator.PerPage);
    }

    public void CursorDown()
    {
        var count = VisibleItems.Count;
        if (count == 0) return;
        if (_index < count - 1) _index++;
        else if (InfiniteScrolling) _index = 0;
        Paginator.Page = _index / Math.Max(1, Paginator.PerPage);
    }

    public void ResetFilter()
    {
        FilterState = FilterState.Unfiltered;
        FilterInput.Reset();
        FilterInput.Blur();
        _filteredIndices.Clear();
        _index = 0;
        UpdatePagination();
    }

    public void NewStatusMessage(string message) => _statusMessage = message;

    public (ListModel Model, Cmd? Command) Update(IMsg msg)
    {
        var cmds = new List<Cmd?>();

        if (msg is WindowSizeMsg ws)
        {
            SetSize(ws.Width, ws.Height);
        }

        if (FilterState == FilterState.Filtering)
        {
            if (msg is KeyPressMsg kp)
            {
                if (KeyMatcher.Matches(kp, KeyMap.CancelWhileFiltering))
                {
                    ResetFilter();
                    return (this, null);
                }
                if (KeyMatcher.Matches(kp, KeyMap.AcceptWhileFiltering))
                {
                    FilterInput.Blur();
                    FilterState = string.IsNullOrEmpty(FilterInput.Value)
                        ? FilterState.Unfiltered
                        : FilterState.FilterApplied;
                    return (this, null);
                }
            }

            var (_, inputCmd) = FilterInput.Update(msg);
            cmds.Add(inputCmd);
            ApplyFilter();
            return (this, Tea.Batch([.. cmds]));
        }

        if (msg is KeyPressMsg keyMsg)
        {
            if (KeyMatcher.Matches(keyMsg, KeyMap.CursorUp)) CursorUp();
            else if (KeyMatcher.Matches(keyMsg, KeyMap.CursorDown)) CursorDown();
            else if (KeyMatcher.Matches(keyMsg, KeyMap.NextPage))
            {
                Paginator.NextPage();
                _index = Paginator.Page * Paginator.PerPage;
            }
            else if (KeyMatcher.Matches(keyMsg, KeyMap.PrevPage))
            {
                Paginator.PrevPage();
                _index = Paginator.Page * Paginator.PerPage;
            }
            else if (KeyMatcher.Matches(keyMsg, KeyMap.GoToStart)) Select(0);
            else if (KeyMatcher.Matches(keyMsg, KeyMap.GoToEnd)) Select(Math.Max(0, VisibleItems.Count - 1));
            else if (FilteringEnabled && KeyMatcher.Matches(keyMsg, KeyMap.Filter))
            {
                FilterState = FilterState.Filtering;
                cmds.Add(FilterInput.Focus());
                return (this, Tea.Batch([.. cmds]));
            }
            else if (FilterState == FilterState.FilterApplied && KeyMatcher.Matches(keyMsg, KeyMap.ClearFilter))
            {
                ResetFilter();
            }
            else if (KeyMatcher.Matches(keyMsg, KeyMap.ShowFullHelp, KeyMap.CloseFullHelp))
            {
                Help.ShowAll = !Help.ShowAll;
            }
        }

        cmds.Add(_delegate.Update(msg, this));
        return (this, Tea.Batch([.. cmds]));
    }

    public string View()
    {
        var sections = new List<string>();

        if (ShowTitle)
        {
            if (FilterState == FilterState.Filtering && ShowFilter)
            {
                sections.Add(Styles.TitleBar.Render(FilterInput.View()));
            }
            else
            {
                sections.Add(Styles.TitleBar.Render(Styles.Title.Render(Title)));
            }
        }

        if (ShowStatusBar)
        {
            var visibleCount = VisibleItems.Count;
            var statusText = !string.IsNullOrEmpty(_statusMessage)
                ? _statusMessage
                : visibleCount == 0
                    ? $"No {ItemNamePlural}"
                    : $"{visibleCount} {(visibleCount == 1 ? ItemNameSingular : ItemNamePlural)}";
            sections.Add(Styles.StatusBar.Render(statusText));
        }

        var visible = VisibleItems;
        if (visible.Count == 0)
        {
            sections.Add(Styles.NoItems.Render($"No {ItemNamePlural}."));
        }
        else
        {
            var (start, end) = Paginator.GetSliceBounds(visible.Count);
            var sb = new StringBuilder();
            for (var i = start; i < end; i++)
            {
                _delegate.Render(sb, this, i, visible[i]);
                if (i < end - 1)
                {
                    sb.Append(new string('\n', _delegate.Spacing + 1));
                }
            }
            sections.Add(sb.ToString());
        }

        if (ShowPagination && Paginator.TotalPages > 1)
        {
            sections.Add(Styles.PaginationStyle.Render(Paginator.View()));
        }

        if (ShowHelp)
        {
            sections.Add(Styles.HelpStyle.Render(Help.View(KeyMap)));
        }

        return string.Join('\n', sections);
    }

    private void ApplyFilter()
    {
        var query = FilterInput.Value;
        _filteredIndices.Clear();
        if (string.IsNullOrEmpty(query))
        {
            _index = 0;
            UpdatePagination();
            return;
        }

        for (var i = 0; i < _items.Count; i++)
        {
            if (FuzzyMatch(_items[i].FilterValue(), query))
            {
                _filteredIndices.Add(i);
            }
        }
        _index = 0;
        UpdatePagination();
    }

    private void UpdatePagination()
    {
        var availHeight = Math.Max(1, _height - 6);
        var itemHeight = Math.Max(1, _delegate.Height + _delegate.Spacing);
        Paginator.PerPage = Math.Max(1, availHeight / itemHeight);
        Paginator.SetTotalPages(Math.Max(1, VisibleItems.Count));
        if (Paginator.Page >= Paginator.TotalPages)
        {
            Paginator.Page = Math.Max(0, Paginator.TotalPages - 1);
        }
    }

    private static bool FuzzyMatch(string text, string pattern)
    {
        var pi = 0;
        foreach (var ch in text)
        {
            if (pi < pattern.Length && char.ToLowerInvariant(ch) == char.ToLowerInvariant(pattern[pi]))
            {
                pi++;
            }
        }
        return pi == pattern.Length;
    }
}
