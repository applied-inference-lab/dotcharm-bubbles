using System.Globalization;
using System.Text;
using DotCharm.Bubbles.Cursor;
using DotCharm.Bubbles.Internal;
using DotCharm.Bubbles.Key;
using DotCharm.BubbleTea;
using DotCharm.Lipgloss;
using DotCharm.Lipgloss.Ansi;
using L = DotCharm.Lipgloss.Lipgloss;
using TeaCursor = DotCharm.BubbleTea.Cursor;

namespace DotCharm.Bubbles.TextArea;

public readonly record struct PromptInfo(int LineNumber, bool Focused);

public sealed record LineInfo(
    int Width,
    int CharWidth,
    int Height,
    int StartColumn,
    int ColumnOffset,
    int RowOffset,
    int CharOffset);

public sealed class TextAreaKeyMap
{
    public KeyBinding CharacterForward { get; set; } = new(KeyBinding.WithKeys("right", "ctrl+f"), KeyBinding.WithHelp("right", "character forward"));
    public KeyBinding CharacterBackward { get; set; } = new(KeyBinding.WithKeys("left", "ctrl+b"), KeyBinding.WithHelp("left", "character backward"));
    public KeyBinding WordForward { get; set; } = new(KeyBinding.WithKeys("alt+right", "ctrl+right", "alt+f"), KeyBinding.WithHelp("alt+right", "word forward"));
    public KeyBinding WordBackward { get; set; } = new(KeyBinding.WithKeys("alt+left", "ctrl+left", "alt+b"), KeyBinding.WithHelp("alt+left", "word backward"));
    public KeyBinding LineNext { get; set; } = new(KeyBinding.WithKeys("down", "ctrl+n"), KeyBinding.WithHelp("down", "next line"));
    public KeyBinding LinePrevious { get; set; } = new(KeyBinding.WithKeys("up", "ctrl+p"), KeyBinding.WithHelp("up", "previous line"));
    public KeyBinding DeleteWordBackward { get; set; } = new(KeyBinding.WithKeys("alt+backspace", "ctrl+w", "ctrl+backspace"), KeyBinding.WithHelp("alt+backspace", "delete word backward"));
    public KeyBinding DeleteWordForward { get; set; } = new(KeyBinding.WithKeys("alt+delete", "alt+d", "ctrl+delete"), KeyBinding.WithHelp("alt+delete", "delete word forward"));
    public KeyBinding DeleteAfterCursor { get; set; } = new(KeyBinding.WithKeys("ctrl+k"), KeyBinding.WithHelp("ctrl+k", "delete after cursor"));
    public KeyBinding DeleteBeforeCursor { get; set; } = new(KeyBinding.WithKeys("ctrl+u"), KeyBinding.WithHelp("ctrl+u", "delete before cursor"));
    public KeyBinding InsertNewline { get; set; } = new(KeyBinding.WithKeys("enter", "ctrl+m"), KeyBinding.WithHelp("enter", "insert newline"));
    public KeyBinding DeleteCharacterBackward { get; set; } = new(KeyBinding.WithKeys("backspace", "shift+backspace", "ctrl+h"), KeyBinding.WithHelp("backspace", "delete character backward"));
    public KeyBinding DeleteCharacterForward { get; set; } = new(KeyBinding.WithKeys("delete", "ctrl+d"), KeyBinding.WithHelp("delete", "delete character forward"));
    public KeyBinding LineStart { get; set; } = new(KeyBinding.WithKeys("home", "ctrl+a"), KeyBinding.WithHelp("home", "line start"));
    public KeyBinding LineEnd { get; set; } = new(KeyBinding.WithKeys("end", "ctrl+e"), KeyBinding.WithHelp("end", "line end"));
    public KeyBinding PageUp { get; set; } = new(KeyBinding.WithKeys("pgup"), KeyBinding.WithHelp("pgup", "page up"));
    public KeyBinding PageDown { get; set; } = new(KeyBinding.WithKeys("pgdown"), KeyBinding.WithHelp("pgdown", "page down"));
    public KeyBinding Paste { get; set; } = new(KeyBinding.WithKeys("ctrl+v"), KeyBinding.WithHelp("ctrl+v", "paste"));
    public KeyBinding InputBegin { get; set; } = new(KeyBinding.WithKeys("alt+<", "ctrl+home"), KeyBinding.WithHelp("alt+<", "input begin"));
    public KeyBinding InputEnd { get; set; } = new(KeyBinding.WithKeys("alt+>", "ctrl+end"), KeyBinding.WithHelp("alt+>", "input end"));
    public KeyBinding CapitalizeWordForward { get; set; } = new(KeyBinding.WithKeys("alt+c"), KeyBinding.WithHelp("alt+c", "capitalize word forward"));
    public KeyBinding LowercaseWordForward { get; set; } = new(KeyBinding.WithKeys("alt+l"), KeyBinding.WithHelp("alt+l", "lowercase word forward"));
    public KeyBinding UppercaseWordForward { get; set; } = new(KeyBinding.WithKeys("alt+u"), KeyBinding.WithHelp("alt+u", "uppercase word forward"));
    public KeyBinding TransposeCharacterBackward { get; set; } = new(KeyBinding.WithKeys("ctrl+t"), KeyBinding.WithHelp("ctrl+t", "transpose character backward"));

    public static TextAreaKeyMap DefaultKeyMap() => new();
}

public sealed class TextAreaStyleState
{
    public Style Base { get; set; } = new();
    public Style CursorLine { get; set; } = new();
    public Style CursorLineNumber { get; set; } = new();
    public Style EndOfBuffer { get; set; } = new();
    public Style LineNumber { get; set; } = new();
    public Style Placeholder { get; set; } = new();
    public Style Prompt { get; set; } = new();
    public Style Text { get; set; } = new();
}

public sealed class TextAreaStyles
{
    public TextAreaStyleState Focused { get; set; } = new();
    public TextAreaStyleState Blurred { get; set; } = new();
    public TextInput.TextInputCursorStyle Cursor { get; set; } = new();

    public static TextAreaStyles DefaultStyles(bool isDark)
    {
        var lightDark = L.LightDark(isDark);
        return new TextAreaStyles
        {
            Focused = new TextAreaStyleState
            {
                CursorLine = new Style().Background(lightDark(L.Color("254"), L.Color("236"))),
                CursorLineNumber = new Style().Foreground(lightDark(L.Color("240"), L.Color("250"))),
                EndOfBuffer = new Style().Foreground(lightDark(L.Color("254"), L.Color("236"))),
                LineNumber = new Style().Foreground(lightDark(L.Color("249"), L.Color("240"))),
                Placeholder = new Style().Foreground(L.Color("240")),
                Prompt = new Style().Foreground(L.Color("7")),
                Text = new Style(),
            },
            Blurred = new TextAreaStyleState
            {
                CursorLine = new Style(),
                CursorLineNumber = new Style().Foreground(lightDark(L.Color("249"), L.Color("240"))),
                EndOfBuffer = new Style().Foreground(lightDark(L.Color("254"), L.Color("236"))),
                LineNumber = new Style().Foreground(lightDark(L.Color("249"), L.Color("240"))),
                Placeholder = new Style().Foreground(L.Color("240")),
                Prompt = new Style().Foreground(L.Color("7")),
                Text = new Style().Foreground(lightDark(L.Color("245"), L.Color("7"))),
            },
            Cursor = new TextInput.TextInputCursorStyle
            {
                Color = L.Color("7"),
                Shape = CursorShape.Block,
                Blink = true,
            },
        };
    }

    public static TextAreaStyles DefaultDarkStyles() => DefaultStyles(true);
    public static TextAreaStyles DefaultLightStyles() => DefaultStyles(false);
}

/// <summary>
/// Multi-line text input component with soft-wrapping, line numbers, scrolling, and virtual/real cursor support.
/// </summary>
public sealed class TextAreaModel
{
    private const int DefaultHeight = 6;
    private const int DefaultWidth = 40;
    private const int DefaultMaxHeight = 99;
    private const int DefaultMaxWidth = 500;

    private readonly RuneSanitizer _sanitizer = new(replaceNewline: "\n", replaceTab: "    ");
    private readonly List<List<Rune>> _lines = [[]];
    private int _row;
    private int _col;
    private int _yOffset;
    private int _width = DefaultWidth;
    private int _height = DefaultHeight;
    private bool _focus;
    private bool _useVirtualCursor = true;
    private CursorModel _virtualCursor = CursorModel.New();
    private TextAreaStyles _styles = TextAreaStyles.DefaultDarkStyles();
    private Func<PromptInfo, string>? _promptFunc;
    private int _promptWidth;

    public string Prompt { get; set; } = "│ ";
    public string Placeholder { get; set; } = string.Empty;
    public bool ShowLineNumbers { get; set; } = true;
    public char EndOfBufferCharacter { get; set; } = '~';
    public int CharLimit { get; set; }
    public int MaxWidth { get; set; } = DefaultMaxWidth;
    public int MaxHeight { get; set; } = DefaultMaxHeight;
    public TextAreaKeyMap KeyMap { get; set; } = TextAreaKeyMap.DefaultKeyMap();

    public bool Focused => _focus;
    public int Line => _row;
    public int LineCount => _lines.Count;
    public int Width => _width;
    public int Height => _height;

    public TextAreaStyles Styles
    {
        get => _styles;
        set
        {
            _styles = value;
            UpdateVirtualCursorStyle();
        }
    }

    public TextAreaModel()
    {
        UpdateVirtualCursorStyle();
    }

    public static TextAreaModel New() => new();

    public void SetWidth(int w) => _width = Math.Clamp(w, 1, MaxWidth);
    public void SetHeight(int h) => _height = Math.Clamp(h, 1, MaxHeight);

    public void SetPromptFunc(int promptWidth, Func<PromptInfo, string> fn)
    {
        _promptWidth = promptWidth;
        _promptFunc = fn;
    }

    public void SetVirtualCursor(bool virtualCursor)
    {
        _useVirtualCursor = virtualCursor;
        UpdateVirtualCursorStyle();
    }

    public string Value
    {
        get => string.Join('\n', _lines.Select(RunesToString));
        set => SetValue(value);
    }

    public int Length => _lines.Sum(static l => l.Count) + Math.Max(0, _lines.Count - 1);

    public void SetValue(string s)
    {
        Reset();
        InsertString(s);
    }

    public void Reset()
    {
        _lines.Clear();
        _lines.Add([]);
        _row = 0;
        _col = 0;
        _yOffset = 0;
    }

    public void InsertString(string s)
    {
        var runes = _sanitizer.Sanitize(s);
        foreach (var r in runes)
        {
            InsertRune(r);
        }
    }

    public void InsertRune(Rune r)
    {
        if (CharLimit > 0 && Length >= CharLimit)
        {
            return;
        }

        if (r.Value == '\n')
        {
            var current = _lines[_row];
            var tail = current.Skip(_col).ToList();
            current.RemoveRange(_col, current.Count - _col);
            _lines.Insert(_row + 1, tail);
            _row++;
            _col = 0;
        }
        else
        {
            _lines[_row].Insert(_col, r);
            _col++;
        }

        EnsureCursorVisible();
    }

    public Cmd? Focus()
    {
        _focus = true;
        return _useVirtualCursor ? _virtualCursor.Focus() : null;
    }

    public void Blur()
    {
        _focus = false;
        if (_useVirtualCursor)
        {
            _virtualCursor.Blur();
        }
    }

    public TeaCursor? Cursor()
    {
        if (!_focus || _useVirtualCursor)
        {
            return null;
        }

        var promptW = _promptFunc is not null ? _promptWidth : AnsiEscape.StringWidth(Prompt);
        var lineNumW = ShowLineNumbers ? 4 : 0;
        var colW = AnsiEscape.StringWidth(RunesToString(_lines[_row].Take(_col)));
        var contentW = ContentWidth();
        var rowOffset = contentW > 0 ? colW / contentW : 0;
        var colInRow = contentW > 0 ? colW % contentW : colW;

        var screenY = (_row - _yOffset) + rowOffset;
        if (screenY < 0 || screenY >= _height)
        {
            return null;
        }

        return new TeaCursor(promptW + lineNumW + colInRow, screenY)
        {
            Shape = _styles.Cursor.Shape,
            Blink = _styles.Cursor.Blink,
            Color = _styles.Cursor.Color,
        };
    }

    public (TextAreaModel Model, Cmd? Command) Update(IMsg msg)
    {
        if (!_focus)
        {
            return (this, null);
        }

        var oldRow = _row;
        var oldCol = _col;

        switch (msg)
        {
            case KeyPressMsg kp:
                if (KeyMatcher.Matches(kp, KeyMap.DeleteCharacterBackward)) DeleteCharBackward();
                else if (KeyMatcher.Matches(kp, KeyMap.DeleteCharacterForward)) DeleteCharForward();
                else if (KeyMatcher.Matches(kp, KeyMap.DeleteWordBackward)) DeleteWordBackward();
                else if (KeyMatcher.Matches(kp, KeyMap.DeleteWordForward)) DeleteWordForward();
                else if (KeyMatcher.Matches(kp, KeyMap.DeleteAfterCursor))
                {
                    _lines[_row].RemoveRange(_col, _lines[_row].Count - _col);
                }
                else if (KeyMatcher.Matches(kp, KeyMap.DeleteBeforeCursor))
                {
                    _lines[_row].RemoveRange(0, _col);
                    _col = 0;
                }
                else if (KeyMatcher.Matches(kp, KeyMap.InsertNewline)) InsertRune(new Rune('\n'));
                else if (KeyMatcher.Matches(kp, KeyMap.CharacterForward)) MoveRight();
                else if (KeyMatcher.Matches(kp, KeyMap.CharacterBackward)) MoveLeft();
                else if (KeyMatcher.Matches(kp, KeyMap.WordForward)) WordForward();
                else if (KeyMatcher.Matches(kp, KeyMap.WordBackward)) WordBackward();
                else if (KeyMatcher.Matches(kp, KeyMap.LineNext)) MoveDown();
                else if (KeyMatcher.Matches(kp, KeyMap.LinePrevious)) MoveUp();
                else if (KeyMatcher.Matches(kp, KeyMap.LineStart)) _col = 0;
                else if (KeyMatcher.Matches(kp, KeyMap.LineEnd)) _col = _lines[_row].Count;
                else if (KeyMatcher.Matches(kp, KeyMap.InputBegin))
                {
                    _row = 0;
                    _col = 0;
                }
                else if (KeyMatcher.Matches(kp, KeyMap.InputEnd))
                {
                    _row = _lines.Count - 1;
                    _col = _lines[_row].Count;
                }
                else if (KeyMatcher.Matches(kp, KeyMap.PageUp))
                {
                    _row = Math.Max(0, _row - _height);
                    _col = Math.Min(_col, _lines[_row].Count);
                }
                else if (KeyMatcher.Matches(kp, KeyMap.PageDown))
                {
                    _row = Math.Min(_lines.Count - 1, _row + _height);
                    _col = Math.Min(_col, _lines[_row].Count);
                }
                else if (KeyMatcher.Matches(kp, KeyMap.TransposeCharacterBackward)) TransposeBackward();
                else if (!string.IsNullOrEmpty(kp.Text))
                {
                    InsertString(kp.Text);
                }
                break;

            case PasteMsg paste:
                InsertString(paste.Content);
                break;
        }

        EnsureCursorVisible();

        Cmd? cmd = null;
        if (_useVirtualCursor)
        {
            (_, cmd) = _virtualCursor.Update(msg);
            if ((oldRow != _row || oldCol != _col) && _virtualCursor.Mode == CursorMode.Blink)
            {
                _virtualCursor.IsBlinked = false;
                cmd = _virtualCursor.Blink();
            }
        }

        return (this, cmd);
    }

    public string View()
    {
        var activeStyle = _focus ? _styles.Focused : _styles.Blurred;
        var sb = new StringBuilder();
        var contentWidth = ContentWidth();

        var isEmpty = _lines.Count == 1 && _lines[0].Count == 0 && !string.IsNullOrEmpty(Placeholder);
        var renderedLines = new List<string>(_height);

        for (var i = 0; i < _height; i++)
        {
            var lineIdx = _yOffset + i;
            var promptStr = _promptFunc is not null
                ? _promptFunc(new PromptInfo(lineIdx, _focus))
                : Prompt;
            var promptView = activeStyle.Prompt.Inline(true).Render(promptStr);

            if (lineIdx >= _lines.Count)
            {
                var lineNumView = ShowLineNumbers
                    ? activeStyle.LineNumber.Inline(true).Render("    ")
                    : string.Empty;
                var eob = activeStyle.EndOfBuffer.Inline(true).Render(EndOfBufferCharacter.ToString());
                renderedLines.Add(promptView + lineNumView + eob);
                continue;
            }

            var isCursorLine = lineIdx == _row && _focus;
            var lineNumText = ShowLineNumbers
                ? string.Format(CultureInfo.InvariantCulture, "{0,3} ", lineIdx + 1)
                : string.Empty;
            var lineNumRendered = ShowLineNumbers
                ? (isCursorLine ? activeStyle.CursorLineNumber : activeStyle.LineNumber).Inline(true).Render(lineNumText)
                : string.Empty;

            if (isEmpty && i == 0)
            {
                var phText = AnsiEscape.Truncate(Placeholder, contentWidth);
                if (_useVirtualCursor && _focus)
                {
                    var first = phText.Length > 0 ? phText[..1] : " ";
                    var rest = phText.Length > 1 ? phText[1..] : string.Empty;
                    _virtualCursor.SetChar(first);
                    renderedLines.Add(promptView + lineNumRendered + _virtualCursor.View() + activeStyle.Placeholder.Inline(true).Render(rest));
                }
                else
                {
                    renderedLines.Add(promptView + lineNumRendered + activeStyle.Placeholder.Inline(true).Render(phText));
                }
                continue;
            }

            var lineRunes = _lines[lineIdx];
            var lineText = RunesToString(lineRunes);
            if (AnsiEscape.StringWidth(lineText) > contentWidth)
            {
                lineText = AnsiText.Cut(lineText, 0, contentWidth);
            }

            string textView;
            if (isCursorLine && _useVirtualCursor)
            {
                var before = RunesToString(lineRunes.Take(_col));
                var cursorChar = _col < lineRunes.Count ? lineRunes[_col].ToString() : " ";
                var after = _col + 1 < lineRunes.Count ? RunesToString(lineRunes.Skip(_col + 1)) : string.Empty;
                _virtualCursor.SetChar(cursorChar);
                var textStyle = isCursorLine ? activeStyle.CursorLine.Inherit(activeStyle.Text) : activeStyle.Text;
                textView = textStyle.Inline(true).Render(before) + _virtualCursor.View() + textStyle.Inline(true).Render(after);
            }
            else
            {
                var textStyle = isCursorLine ? activeStyle.CursorLine.Inherit(activeStyle.Text) : activeStyle.Text;
                textView = textStyle.Inline(true).Render(lineText);
            }

            renderedLines.Add(promptView + lineNumRendered + textView);
        }

        sb.Append(string.Join('\n', renderedLines));
        return activeStyle.Base.Render(sb.ToString());
    }

    private int ContentWidth()
    {
        var promptW = _promptFunc is not null ? _promptWidth : AnsiEscape.StringWidth(Prompt);
        var lineNumW = ShowLineNumbers ? 4 : 0;
        return Math.Max(1, _width - promptW - lineNumW);
    }

    private void EnsureCursorVisible()
    {
        if (_row < _yOffset)
        {
            _yOffset = _row;
        }
        else if (_row >= _yOffset + _height)
        {
            _yOffset = _row - _height + 1;
        }
    }

    private void MoveLeft()
    {
        if (_col > 0)
        {
            _col--;
        }
        else if (_row > 0)
        {
            _row--;
            _col = _lines[_row].Count;
        }
    }

    private void MoveRight()
    {
        if (_col < _lines[_row].Count)
        {
            _col++;
        }
        else if (_row < _lines.Count - 1)
        {
            _row++;
            _col = 0;
        }
    }

    private void MoveUp()
    {
        if (_row > 0)
        {
            _row--;
            _col = Math.Min(_col, _lines[_row].Count);
        }
    }

    private void MoveDown()
    {
        if (_row < _lines.Count - 1)
        {
            _row++;
            _col = Math.Min(_col, _lines[_row].Count);
        }
    }

    private void WordBackward()
    {
        if (_col == 0)
        {
            MoveLeft();
            return;
        }
        var line = _lines[_row];
        var i = _col - 1;
        while (i > 0 && Rune.IsWhiteSpace(line[i])) i--;
        while (i > 0 && !Rune.IsWhiteSpace(line[i - 1])) i--;
        _col = i;
    }

    private void WordForward()
    {
        var line = _lines[_row];
        if (_col >= line.Count)
        {
            MoveRight();
            return;
        }
        var i = _col;
        while (i < line.Count && Rune.IsWhiteSpace(line[i])) i++;
        while (i < line.Count && !Rune.IsWhiteSpace(line[i])) i++;
        _col = i;
    }

    private void DeleteCharBackward()
    {
        if (_col > 0)
        {
            _lines[_row].RemoveAt(_col - 1);
            _col--;
        }
        else if (_row > 0)
        {
            var prevLen = _lines[_row - 1].Count;
            _lines[_row - 1].AddRange(_lines[_row]);
            _lines.RemoveAt(_row);
            _row--;
            _col = prevLen;
        }
    }

    private void DeleteCharForward()
    {
        if (_col < _lines[_row].Count)
        {
            _lines[_row].RemoveAt(_col);
        }
        else if (_row < _lines.Count - 1)
        {
            _lines[_row].AddRange(_lines[_row + 1]);
            _lines.RemoveAt(_row + 1);
        }
    }

    private void DeleteWordBackward()
    {
        if (_col == 0)
        {
            DeleteCharBackward();
            return;
        }
        var oldCol = _col;
        WordBackward();
        _lines[_row].RemoveRange(_col, oldCol - _col);
    }

    private void DeleteWordForward()
    {
        var line = _lines[_row];
        if (_col >= line.Count)
        {
            DeleteCharForward();
            return;
        }
        var i = _col;
        while (i < line.Count && Rune.IsWhiteSpace(line[i])) i++;
        while (i < line.Count && !Rune.IsWhiteSpace(line[i])) i++;
        line.RemoveRange(_col, i - _col);
    }

    private void TransposeBackward()
    {
        var line = _lines[_row];
        if (line.Count < 2 || _col == 0)
        {
            return;
        }
        var idx = _col >= line.Count ? line.Count - 1 : _col;
        (line[idx - 1], line[idx]) = (line[idx], line[idx - 1]);
        if (_col < line.Count)
        {
            _col++;
        }
    }

    private void UpdateVirtualCursorStyle()
    {
        _virtualCursor.Style = new Style().Foreground(_styles.Cursor.Color);
        _virtualCursor.BlinkSpeed = _styles.Cursor.BlinkSpeed;
        _virtualCursor.SetMode(_styles.Cursor.Blink ? CursorMode.Blink : CursorMode.Static);
    }

    private static string RunesToString(IEnumerable<Rune> runes)
    {
        var sb = new StringBuilder();
        foreach (var r in runes)
        {
            sb.Append(r.ToString());
        }
        return sb.ToString();
    }
}
