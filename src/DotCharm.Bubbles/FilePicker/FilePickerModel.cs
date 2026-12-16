using System.Globalization;
using System.Text;
using DotCharm.Bubbles.Internal;
using DotCharm.Bubbles.Key;
using DotCharm.BubbleTea;
using DotCharm.Lipgloss;
using L = DotCharm.Lipgloss.Lipgloss;

namespace DotCharm.Bubbles.FilePicker;

public sealed record ReadDirMsg(int Id, IReadOnlyList<FileSystemInfo> Entries) : IMsg;
public sealed record ReadDirErrorMsg(int Id, Exception Error) : IMsg;

public sealed class FilePickerKeyMap
{
    public KeyBinding GoToTop { get; set; } = new(KeyBinding.WithKeys("g"), KeyBinding.WithHelp("g", "first"));
    public KeyBinding GoToLast { get; set; } = new(KeyBinding.WithKeys("G"), KeyBinding.WithHelp("G", "last"));
    public KeyBinding Down { get; set; } = new(KeyBinding.WithKeys("j", "down", "ctrl+n"), KeyBinding.WithHelp("j", "down"));
    public KeyBinding Up { get; set; } = new(KeyBinding.WithKeys("k", "up", "ctrl+p"), KeyBinding.WithHelp("k", "up"));
    public KeyBinding PageUp { get; set; } = new(KeyBinding.WithKeys("K", "pgup"), KeyBinding.WithHelp("pgup", "page up"));
    public KeyBinding PageDown { get; set; } = new(KeyBinding.WithKeys("J", "pgdown"), KeyBinding.WithHelp("pgdown", "page down"));
    public KeyBinding Back { get; set; } = new(KeyBinding.WithKeys("h", "backspace", "left", "esc"), KeyBinding.WithHelp("h", "back"));
    public KeyBinding Open { get; set; } = new(KeyBinding.WithKeys("l", "right", "enter"), KeyBinding.WithHelp("l", "open"));
    public KeyBinding Select { get; set; } = new(KeyBinding.WithKeys("enter"), KeyBinding.WithHelp("enter", "select"));

    public static FilePickerKeyMap DefaultKeyMap() => new();
}

public sealed class FilePickerStyles
{
    public Style DisabledCursor { get; set; } = new();
    public Style Cursor { get; set; } = new();
    public Style Symlink { get; set; } = new();
    public Style Directory { get; set; } = new();
    public Style File { get; set; } = new();
    public Style DisabledFile { get; set; } = new();
    public Style Permission { get; set; } = new();
    public Style Selected { get; set; } = new();
    public Style DisabledSelected { get; set; } = new();
    public Style FileSize { get; set; } = new();
    public Style EmptyDirectory { get; set; } = new();

    public static FilePickerStyles DefaultStyles() => new()
    {
        DisabledCursor = new Style().Foreground(L.Color("247")),
        Cursor = new Style().Foreground(L.Color("212")),
        Symlink = new Style().Foreground(L.Color("36")),
        Directory = new Style().Foreground(L.Color("99")),
        File = new Style(),
        DisabledFile = new Style().Foreground(L.Color("243")),
        Permission = new Style().Foreground(L.Color("244")),
        Selected = new Style().Foreground(L.Color("212")).Bold(true),
        DisabledSelected = new Style().Foreground(L.Color("247")),
        FileSize = new Style().Foreground(L.Color("240")).Width(7).Align(DotCharm.Lipgloss.Position.Right),
        EmptyDirectory = new Style().Foreground(L.Color("240")).PaddingLeft(2),
    };
}

/// <summary>
/// Interactive local filesystem picker component.
/// </summary>
public sealed class FilePickerModel
{
    private const int MarginBottom = 5;

    private readonly int _id = IdGenerator.Next();
    private List<FileSystemInfo> _files = [];
    private readonly Stack<int> _selectedStack = new();
    private readonly Stack<int> _minStack = new();
    private readonly Stack<int> _maxStack = new();
    private int _selected;
    private int _min;
    private int _max;

    public string Path { get; set; } = string.Empty;
    public string CurrentDirectory { get; set; } = ".";
    public List<string> AllowedTypes { get; set; } = [];
    public bool ShowHidden { get; set; }
    public bool ShowPermissions { get; set; } = true;
    public bool ShowSize { get; set; } = true;
    public bool DirAllowed { get; set; }
    public bool FileAllowed { get; set; } = true;
    public string Cursor { get; set; } = ">";
    public int Height { get; set; } = 10;
    public bool AutoHeight { get; set; } = true;
    public FilePickerKeyMap KeyMap { get; set; } = FilePickerKeyMap.DefaultKeyMap();
    public FilePickerStyles Styles { get; set; } = FilePickerStyles.DefaultStyles();

    public static FilePickerModel New() => new();

    public Cmd? Init()
    {
        LoadDirectorySync(CurrentDirectory, ShowHidden);
        return ReadDir(CurrentDirectory, ShowHidden);
    }

    public (bool Selected, string Path) DidSelectFile(IMsg msg)
    {
        if (msg is not KeyPressMsg kp || !KeyMatcher.Matches(kp, KeyMap.Select))
        {
            return (false, string.Empty);
        }

        if (_files.Count == 0 || _selected < 0 || _selected >= _files.Count)
        {
            return (false, string.Empty);
        }

        var entry = _files[_selected];
        var isDir = entry is DirectoryInfo;
        if ((isDir && !DirAllowed) || (!isDir && !FileAllowed))
        {
            return (false, string.Empty);
        }

        if (!CanSelect(entry.Name))
        {
            return (false, string.Empty);
        }

        return (true, entry.FullName);
    }

    public (bool Selected, string Path) DidSelectDisabledFile(IMsg msg)
    {
        if (msg is not KeyPressMsg kp || !KeyMatcher.Matches(kp, KeyMap.Select))
        {
            return (false, string.Empty);
        }

        if (_files.Count == 0 || _selected < 0 || _selected >= _files.Count)
        {
            return (false, string.Empty);
        }

        var entry = _files[_selected];
        if (entry is DirectoryInfo || CanSelect(entry.Name))
        {
            return (false, string.Empty);
        }

        return (true, entry.FullName);
    }

    public (FilePickerModel Model, Cmd? Command) Update(IMsg msg)
    {
        switch (msg)
        {
            case ReadDirMsg readDir when readDir.Id == _id:
                _files = [.. readDir.Entries];
                _max = Math.Max(_max, Height - 1);
                return (this, null);

            case WindowSizeMsg ws:
                if (AutoHeight)
                {
                    Height = Math.Max(1, ws.Height - MarginBottom);
                }
                _max = Math.Max(0, Height - 1);
                return (this, null);

            case KeyPressMsg kp:
                if (KeyMatcher.Matches(kp, KeyMap.GoToTop))
                {
                    _selected = 0;
                    _min = 0;
                    _max = Math.Max(0, Height - 1);
                }
                else if (KeyMatcher.Matches(kp, KeyMap.GoToLast))
                {
                    _selected = Math.Max(0, _files.Count - 1);
                    _min = Math.Max(0, _files.Count - Height);
                    _max = Math.Max(0, _files.Count - 1);
                }
                else if (KeyMatcher.Matches(kp, KeyMap.Down))
                {
                    if (_selected < _files.Count - 1)
                    {
                        _selected++;
                        if (_selected > _max)
                        {
                            _min++;
                            _max++;
                        }
                    }
                }
                else if (KeyMatcher.Matches(kp, KeyMap.Up))
                {
                    if (_selected > 0)
                    {
                        _selected--;
                        if (_selected < _min)
                        {
                            _min--;
                            _max--;
                        }
                    }
                }
                else if (KeyMatcher.Matches(kp, KeyMap.PageDown))
                {
                    _selected = Math.Min(Math.Max(0, _files.Count - 1), _selected + Height);
                    _min = Math.Max(0, _selected - Height + 1);
                    _max = Math.Max(_min + Height - 1, _selected);
                }
                else if (KeyMatcher.Matches(kp, KeyMap.PageUp))
                {
                    _selected = Math.Max(0, _selected - Height);
                    _min = Math.Min(_min, _selected);
                    _max = _min + Height - 1;
                }
                else if (KeyMatcher.Matches(kp, KeyMap.Back))
                {
                    var parent = System.IO.Path.GetDirectoryName(System.IO.Path.GetFullPath(CurrentDirectory));
                    if (!string.IsNullOrEmpty(parent))
                    {
                        CurrentDirectory = parent;
                        _selected = _selectedStack.Count > 0 ? _selectedStack.Pop() : 0;
                        _min = _minStack.Count > 0 ? _minStack.Pop() : 0;
                        _max = _maxStack.Count > 0 ? _maxStack.Pop() : Math.Max(0, Height - 1);
                        LoadDirectorySync(CurrentDirectory, ShowHidden);
                        return (this, null);
                    }
                }
                else if (KeyMatcher.Matches(kp, KeyMap.Open))
                {
                    if (_files.Count == 0 || _selected < 0 || _selected >= _files.Count)
                    {
                        return (this, null);
                    }

                    var entry = _files[_selected];
                    if (entry is DirectoryInfo dir)
                    {
                        CurrentDirectory = dir.FullName;
                        _selectedStack.Push(_selected);
                        _minStack.Push(_min);
                        _maxStack.Push(_max);
                        _selected = 0;
                        _min = 0;
                        _max = Math.Max(0, Height - 1);
                        LoadDirectorySync(CurrentDirectory, ShowHidden);
                        return (this, null);
                    }

                    if (FileAllowed && CanSelect(entry.Name))
                    {
                        Path = entry.FullName;
                    }
                }
                break;
        }

        return (this, null);
    }

    public string View()
    {
        if (_files.Count == 0)
        {
            return Styles.EmptyDirectory.Height(Height).MaxHeight(Height).Render("Bummer. No Files Found.");
        }

        var sb = new StringBuilder();
        var visibleCount = 0;
        for (var i = _min; i < _files.Count && i <= _max; i++)
        {
            var entry = _files[i];
            var isDir = entry is DirectoryInfo;
            var disabled = !isDir && !CanSelect(entry.Name);
            var isSelected = i == _selected;

            var cursor = isSelected
                ? (disabled ? Styles.DisabledCursor : Styles.Cursor).Render(Cursor)
                : new string(' ', L.Width(Cursor));

            var perms = ShowPermissions
                ? Styles.Permission.Render(isDir ? "drwxr-xr-x " : "-rw-r--r-- ")
                : string.Empty;

            var sizeStr = string.Empty;
            if (ShowSize)
            {
                var sizeText = entry is FileInfo fi ? FormatSize(fi.Length) : string.Empty;
                sizeStr = Styles.FileSize.Render(sizeText) + " ";
            }

            var nameStyle = isSelected
                ? (disabled ? Styles.DisabledSelected : Styles.Selected)
                : isDir
                    ? Styles.Directory
                    : disabled
                        ? Styles.DisabledFile
                        : Styles.File;

            var displayName = isDir ? entry.Name + "/" : entry.Name;
            sb.Append(cursor).Append(' ').Append(perms).Append(sizeStr).AppendLine(nameStyle.Render(displayName));
            visibleCount++;
        }

        while (visibleCount < Height)
        {
            sb.AppendLine();
            visibleCount++;
        }

        return sb.ToString().TrimEnd('\r', '\n');
    }

    private void LoadDirectorySync(string path, bool showHidden)
    {
        try
        {
            var dir = new DirectoryInfo(path);
            _files = dir.EnumerateFileSystemInfos()
                .Where(e => showHidden || !IsHidden(e))
                .OrderByDescending(static e => e is DirectoryInfo)
                .ThenBy(static e => e.Name, StringComparer.OrdinalIgnoreCase)
                .ToList();
            _max = Math.Max(_max, Height - 1);
        }
        catch
        {
            _files = [];
        }
    }

    private Cmd ReadDir(string path, bool showHidden)
    {
        var id = _id;
        return () =>
        {
            try
            {
                var dir = new DirectoryInfo(path);
                var entries = dir.EnumerateFileSystemInfos()
                    .Where(e => showHidden || !IsHidden(e))
                    .OrderByDescending(static e => e is DirectoryInfo)
                    .ThenBy(static e => e.Name, StringComparer.OrdinalIgnoreCase)
                    .ToList();
                return new ReadDirMsg(id, entries);
            }
            catch (Exception ex)
            {
                return new ReadDirErrorMsg(id, ex);
            }
        };
    }

    private bool CanSelect(string fileName)
    {
        if (AllowedTypes.Count == 0)
        {
            return true;
        }
        return AllowedTypes.Any(ext => fileName.EndsWith(ext, StringComparison.OrdinalIgnoreCase));
    }

    private static bool IsHidden(FileSystemInfo info) =>
        info.Name.StartsWith('.') || (info.Attributes & FileAttributes.Hidden) != 0;

    private static string FormatSize(long bytes)
    {
        string[] units = ["B", "kB", "MB", "GB", "TB"];
        double size = bytes;
        var unit = 0;
        while (size >= 1000 && unit < units.Length - 1)
        {
            size /= 1000;
            unit++;
        }
        return unit == 0
            ? string.Format(CultureInfo.InvariantCulture, "{0}B", bytes)
            : string.Format(CultureInfo.InvariantCulture, "{0:0.#}{1}", size, units[unit]);
    }
}
