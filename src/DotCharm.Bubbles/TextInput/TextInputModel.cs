using System.Text;
using DotCharm.Bubbles.Cursor;
using DotCharm.Bubbles.Internal;
using DotCharm.Bubbles.Key;
using DotCharm.BubbleTea;
using DotCharm.Lipgloss;
using DotCharm.Lipgloss.Ansi;
using L = DotCharm.Lipgloss.Lipgloss;
using TeaCursor = DotCharm.BubbleTea.Cursor;

namespace DotCharm.Bubbles.TextInput;

public enum EchoMode
{
    Normal = 0,
    Password = 1,
    None = 2,
}

public delegate Exception? ValidateFunc(string value);

public sealed class TextInputKeyMap
{
    public KeyBinding CharacterForward { get; set; } = new(KeyBinding.WithKeys("right", "ctrl+f"));
    public KeyBinding CharacterBackward { get; set; } = new(KeyBinding.WithKeys("left", "ctrl+b"));
    public KeyBinding WordForward { get; set; } = new(KeyBinding.WithKeys("alt+right", "ctrl+right", "alt+f"));
    public KeyBinding WordBackward { get; set; } = new(KeyBinding.WithKeys("alt+left", "ctrl+left", "alt+b"));
    public KeyBinding DeleteWordBackward { get; set; } = new(KeyBinding.WithKeys("alt+backspace", "ctrl+w", "ctrl+backspace"));
    public KeyBinding DeleteWordForward { get; set; } = new(KeyBinding.WithKeys("alt+delete", "alt+d", "ctrl+delete"));
    public KeyBinding DeleteAfterCursor { get; set; } = new(KeyBinding.WithKeys("ctrl+k"));
    public KeyBinding DeleteBeforeCursor { get; set; } = new(KeyBinding.WithKeys("ctrl+u"));
    public KeyBinding DeleteCharacterBackward { get; set; } = new(KeyBinding.WithKeys("backspace", "shift+backspace", "ctrl+h"));
    public KeyBinding DeleteCharacterForward { get; set; } = new(KeyBinding.WithKeys("delete", "ctrl+d"));
    public KeyBinding LineStart { get; set; } = new(KeyBinding.WithKeys("home", "ctrl+a"));
    public KeyBinding LineEnd { get; set; } = new(KeyBinding.WithKeys("end", "ctrl+e"));
    public KeyBinding Paste { get; set; } = new(KeyBinding.WithKeys("ctrl+v"));
    public KeyBinding AcceptSuggestion { get; set; } = new(KeyBinding.WithKeys("tab"));
    public KeyBinding NextSuggestion { get; set; } = new(KeyBinding.WithKeys("down", "ctrl+n"));
    public KeyBinding PrevSuggestion { get; set; } = new(KeyBinding.WithKeys("up", "ctrl+p"));

    public static TextInputKeyMap DefaultKeyMap() => new();
}

public sealed class TextInputStyleState
{
    public Style Text { get; set; } = new();
    public Style Placeholder { get; set; } = new();
    public Style Suggestion { get; set; } = new();
    public Style Prompt { get; set; } = new();
}

public sealed class TextInputCursorStyle
{
    public ITerminalColor Color { get; set; } = L.Color("7");
    public CursorShape Shape { get; set; } = CursorShape.Block;
    public bool Blink { get; set; } = true;
    public TimeSpan BlinkSpeed { get; set; } = TimeSpan.FromMilliseconds(530);
}

public sealed class TextInputStyles
{
    public TextInputStyleState Focused { get; set; } = new();
    public TextInputStyleState Blurred { get; set; } = new();
    public TextInputCursorStyle Cursor { get; set; } = new();

    public static TextInputStyles DefaultStyles(bool isDark)
    {
        var lightDark = L.LightDark(isDark);
        return new TextInputStyles
        {
            Focused = new TextInputStyleState
            {
                Placeholder = new Style().Foreground(L.Color("240")),
                Suggestion = new Style().Foreground(L.Color("240")),
                Prompt = new Style().Foreground(L.Color("7")),
                Text = new Style(),
            },
            Blurred = new TextInputStyleState
            {
                Placeholder = new Style().Foreground(L.Color("240")),
                Suggestion = new Style().Foreground(L.Color("240")),
                Prompt = new Style().Foreground(L.Color("7")),
                Text = new Style().Foreground(lightDark(L.Color("245"), L.Color("7"))),
            },
            Cursor = new TextInputCursorStyle
            {
                Color = L.Color("7"),
                Shape = CursorShape.Block,
                Blink = true,
            },
        };
    }

    public static TextInputStyles DefaultDarkStyles() => DefaultStyles(true);
    public static TextInputStyles DefaultLightStyles() => DefaultStyles(false);
}

/// <summary>
/// Single-line text input component with echo modes, validation, suggestions, and virtual/real cursor support.
/// </summary>
public sealed class TextInputModel
{
    private readonly RuneSanitizer _sanitizer = new(replaceNewline: string.Empty, replaceTab: string.Empty);
    private List<Rune> _value = [];
    private bool _focus;
    private int _pos;
    private int _offset;
    private int _offsetRight;
    private int _width;
    private bool _useVirtualCursor = true;
    private CursorModel _virtualCursor = CursorModel.New();
    private TextInputStyles _styles = TextInputStyles.DefaultDarkStyles();
    private List<Rune[]> _suggestions = [];
    private List<Rune[]> _matchedSuggestions = [];
    private int _currentSuggestionIndex;

    public Exception? Error { get; set; }
    public string Prompt { get; set; } = "> ";
    public string Placeholder { get; set; } = string.Empty;
    public EchoMode EchoMode { get; set; } = EchoMode.Normal;
    public Rune EchoCharacter { get; set; } = new('*');
    public int CharLimit { get; set; }
    public TextInputKeyMap KeyMap { get; set; } = TextInputKeyMap.DefaultKeyMap();
    public ValidateFunc? Validate { get; set; }
    public bool ShowSuggestions { get; set; }

    public bool Focused => _focus;
    public int Position => _pos;
    public bool VirtualCursor => _useVirtualCursor;
    public int Width
    {
        get => _width;
        set
        {
            _width = value;
            HandleOverflow();
        }
    }

    public TextInputStyles Styles
    {
        get => _styles;
        set
        {
            _styles = value;
            UpdateVirtualCursorStyle();
        }
    }

    public TextInputModel()
    {
        UpdateVirtualCursorStyle();
    }

    public static TextInputModel New() => new();

    public void SetVirtualCursor(bool virtualCursor)
    {
        _useVirtualCursor = virtualCursor;
        UpdateVirtualCursorStyle();
    }

    public void SetWidth(int width) => Width = width;

    public void SetValue(string s)
    {
        var runes = _sanitizer.Sanitize(s);
        SetValueInternal(runes);
        SetCursor(_value.Count);
    }

    public string Value
    {
        get => RunesToString(_value);
        set => SetValue(value);
    }

    public void SetCursor(int pos)
    {
        _pos = Math.Clamp(pos, 0, _value.Count);
        HandleOverflow();
    }

    public void CursorStart() => SetCursor(0);
    public void CursorEnd() => SetCursor(_value.Count);

    public void Reset()
    {
        _value.Clear();
        SetCursor(0);
        Error = Validate is not null ? Validate(string.Empty) : null;
        UpdateSuggestions();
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

    public void SetSuggestions(IEnumerable<string> suggestions)
    {
        _suggestions = suggestions.Select(static s => s.EnumerateRunes().ToArray()).ToList();
        UpdateSuggestions();
    }

    public IReadOnlyList<string> AvailableSuggestions =>
        _suggestions.Select(static r => RunesToString(r)).ToList();

    public IReadOnlyList<string> MatchedSuggestions =>
        _matchedSuggestions.Select(static r => RunesToString(r)).ToList();

    public int CurrentSuggestionIndex => _currentSuggestionIndex;

    public string CurrentSuggestion =>
        _currentSuggestionIndex >= 0 && _currentSuggestionIndex < _matchedSuggestions.Count
            ? RunesToString(_matchedSuggestions[_currentSuggestionIndex])
            : string.Empty;

    public TeaCursor? Cursor()
    {
        if (!_focus || _useVirtualCursor)
        {
            return null;
        }

        var promptWidth = AnsiEscape.StringWidth(Prompt);
        var xOffset = 0;
        if (_pos > _offset)
        {
            var slice = EchoTransform(_value.Skip(_offset).Take(_pos - _offset));
            xOffset = AnsiEscape.StringWidth(slice);
        }

        return new TeaCursor(promptWidth + xOffset, 0)
        {
            Shape = _styles.Cursor.Shape,
            Blink = _styles.Cursor.Blink,
            Color = _styles.Cursor.Color,
        };
    }

    public (TextInputModel Model, Cmd? Command) Update(IMsg msg)
    {
        if (!_focus)
        {
            return (this, null);
        }

        var oldPos = _pos;

        switch (msg)
        {
            case KeyPressMsg kp:
                if (KeyMatcher.Matches(kp, KeyMap.DeleteWordBackward)) DeleteWordBackward();
                else if (KeyMatcher.Matches(kp, KeyMap.DeleteCharacterBackward))
                {
                    if (_value.Count > 0 && _pos > 0)
                    {
                        _value.RemoveAt(_pos - 1);
                        if (_pos > 0) SetCursor(_pos - 1);
                        ValidateCurrent();
                    }
                }
                else if (KeyMatcher.Matches(kp, KeyMap.WordBackward)) WordBackward();
                else if (KeyMatcher.Matches(kp, KeyMap.CharacterBackward))
                {
                    if (_pos > 0) SetCursor(_pos - 1);
                }
                else if (KeyMatcher.Matches(kp, KeyMap.WordForward)) WordForward();
                else if (KeyMatcher.Matches(kp, KeyMap.CharacterForward))
                {
                    if (_pos < _value.Count) SetCursor(_pos + 1);
                }
                else if (KeyMatcher.Matches(kp, KeyMap.LineStart)) CursorStart();
                else if (KeyMatcher.Matches(kp, KeyMap.DeleteCharacterForward))
                {
                    if (_value.Count > 0 && _pos < _value.Count)
                    {
                        _value.RemoveAt(_pos);
                        ValidateCurrent();
                    }
                }
                else if (KeyMatcher.Matches(kp, KeyMap.LineEnd)) CursorEnd();
                else if (KeyMatcher.Matches(kp, KeyMap.DeleteAfterCursor))
                {
                    _value.RemoveRange(_pos, _value.Count - _pos);
                    ValidateCurrent();
                }
                else if (KeyMatcher.Matches(kp, KeyMap.DeleteBeforeCursor))
                {
                    _value.RemoveRange(0, _pos);
                    SetCursor(0);
                    ValidateCurrent();
                }
                else if (KeyMatcher.Matches(kp, KeyMap.DeleteWordForward)) DeleteWordForward();
                else if (KeyMatcher.Matches(kp, KeyMap.NextSuggestion))
                {
                    NextSuggestion();
                    break;
                }
                else if (KeyMatcher.Matches(kp, KeyMap.PrevSuggestion))
                {
                    PrevSuggestion();
                    break;
                }
                else if (KeyMatcher.Matches(kp, KeyMap.AcceptSuggestion))
                {
                    if (CanAcceptSuggestion())
                    {
                        var suggestion = _matchedSuggestions[_currentSuggestionIndex];
                        _value = [.. suggestion];
                        CursorEnd();
                        ValidateCurrent();
                    }
                }
                else if (!string.IsNullOrEmpty(kp.Text))
                {
                    InsertRunesFromUserInput(_sanitizer.Sanitize(kp.Text));
                }

                UpdateSuggestions();
                break;

            case PasteMsg paste:
                InsertRunesFromUserInput(_sanitizer.Sanitize(paste.Content));
                UpdateSuggestions();
                break;
        }

        Cmd? cmd = null;
        if (_useVirtualCursor)
        {
            (_, cmd) = _virtualCursor.Update(msg);
            if (oldPos != _pos && _virtualCursor.Mode == CursorMode.Blink)
            {
                _virtualCursor.IsBlinked = false;
                cmd = _virtualCursor.Blink();
            }
        }

        HandleOverflow();
        return (this, cmd);
    }

    public string View()
    {
        var activeStyle = _focus ? _styles.Focused : _styles.Blurred;
        var promptView = activeStyle.Prompt.Inline(true).Render(Prompt);

        if (_value.Count == 0 && !string.IsNullOrEmpty(Placeholder))
        {
            return promptView + PlaceholderView(activeStyle);
        }

        var visible = _value.Skip(_offset).Take(Math.Max(0, _offsetRight - _offset)).ToList();
        var cursorPos = Math.Clamp(_pos - _offset, 0, visible.Count);

        var sb = new StringBuilder();
        sb.Append(promptView);

        var before = EchoTransform(visible.Take(cursorPos));
        if (before.Length > 0)
        {
            sb.Append(activeStyle.Text.Inline(true).Render(before));
        }

        if (_useVirtualCursor && _focus)
        {
            var cursorChar = cursorPos < visible.Count
                ? EchoTransform(visible.Skip(cursorPos).Take(1))
                : " ";

            if (cursorPos >= visible.Count && CanAcceptSuggestion())
            {
                var suggestion = _matchedSuggestions[_currentSuggestionIndex];
                if (_pos < suggestion.Length)
                {
                    cursorChar = suggestion[_pos].ToString();
                }
            }

            _virtualCursor.SetChar(cursorChar);
            sb.Append(_virtualCursor.View());

            if (cursorPos + 1 < visible.Count)
            {
                var after = EchoTransform(visible.Skip(cursorPos + 1));
                sb.Append(activeStyle.Text.Inline(true).Render(after));
            }
        }
        else if (cursorPos < visible.Count)
        {
            var after = EchoTransform(visible.Skip(cursorPos));
            sb.Append(activeStyle.Text.Inline(true).Render(after));
        }

        if (_focus && CanAcceptSuggestion())
        {
            var suggestion = _matchedSuggestions[_currentSuggestionIndex];
            var startIdx = _useVirtualCursor && _pos == _value.Count ? _value.Count + 1 : _value.Count;
            if (startIdx < suggestion.Length)
            {
                var completion = RunesToString(suggestion.Skip(startIdx));
                sb.Append(activeStyle.Suggestion.Inline(true).Render(completion));
            }
        }

        return sb.ToString();
    }

    private string PlaceholderView(TextInputStyleState style)
    {
        var phRunes = Placeholder.EnumerateRunes().ToList();
        if (_width > 0 && phRunes.Count > _width)
        {
            phRunes = phRunes.Take(_width).ToList();
        }

        if (!_focus || !_useVirtualCursor)
        {
            return style.Placeholder.Inline(true).Render(RunesToString(phRunes));
        }

        var first = phRunes.Count > 0 ? phRunes[0].ToString() : " ";
        _virtualCursor.SetChar(first);
        var rest = phRunes.Count > 1 ? RunesToString(phRunes.Skip(1)) : string.Empty;
        return _virtualCursor.View() + style.Placeholder.Inline(true).Render(rest);
    }

    private void InsertRunesFromUserInput(List<Rune> runes)
    {
        if (runes.Count == 0)
        {
            return;
        }

        int availSpace = CharLimit > 0 ? Math.Max(0, CharLimit - _value.Count) : runes.Count;
        if (availSpace <= 0)
        {
            return;
        }

        var toInsert = runes.Count > availSpace ? runes.Take(availSpace).ToList() : runes;
        _value.InsertRange(_pos, toInsert);
        SetCursor(_pos + toInsert.Count);
        ValidateCurrent();
    }

    private void SetValueInternal(List<Rune> runes)
    {
        if (CharLimit > 0 && runes.Count > CharLimit)
        {
            _value = runes.Take(CharLimit).ToList();
        }
        else
        {
            _value = runes;
        }

        if (_pos > _value.Count)
        {
            _pos = _value.Count;
        }

        ValidateCurrent();
        UpdateSuggestions();
    }

    private void ValidateCurrent()
    {
        Error = Validate is not null ? Validate(Value) : null;
    }

    private void HandleOverflow()
    {
        if (_width <= 0 || AnsiEscape.StringWidth(EchoTransform(_value)) <= _width)
        {
            _offset = 0;
            _offsetRight = _value.Count;
            return;
        }

        _offsetRight = Math.Min(_offsetRight, _value.Count);
        if (_pos < _offset)
        {
            _offset = _pos;
            var w = 0;
            var i = _offset;
            while (i < _value.Count && w < _width)
            {
                w += RuneDisplayWidth(_value[i]);
                i++;
            }
            _offsetRight = i;
        }
        else if (_pos >= _offsetRight)
        {
            _offsetRight = _pos;
            var w = 0;
            var i = _offsetRight;
            while (i > 0 && w < _width)
            {
                w += RuneDisplayWidth(_value[i - 1]);
                i--;
            }
            _offset = i;
        }
    }

    private void WordBackward()
    {
        if (_pos == 0 || _value.Count == 0)
        {
            return;
        }
        var i = _pos - 1;
        while (i > 0 && Rune.IsWhiteSpace(_value[i])) i--;
        while (i > 0 && !Rune.IsWhiteSpace(_value[i - 1])) i--;
        SetCursor(i);
    }

    private void WordForward()
    {
        if (_pos >= _value.Count || _value.Count == 0)
        {
            return;
        }
        var i = _pos;
        while (i < _value.Count && Rune.IsWhiteSpace(_value[i])) i++;
        while (i < _value.Count && !Rune.IsWhiteSpace(_value[i])) i++;
        SetCursor(i);
    }

    private void DeleteWordBackward()
    {
        if (_pos == 0 || _value.Count == 0)
        {
            return;
        }
        var oldPos = _pos;
        WordBackward();
        _value.RemoveRange(_pos, oldPos - _pos);
        ValidateCurrent();
    }

    private void DeleteWordForward()
    {
        if (_pos >= _value.Count || _value.Count == 0)
        {
            return;
        }
        var i = _pos;
        while (i < _value.Count && Rune.IsWhiteSpace(_value[i])) i++;
        while (i < _value.Count && !Rune.IsWhiteSpace(_value[i])) i++;
        _value.RemoveRange(_pos, i - _pos);
        ValidateCurrent();
    }

    private bool CanAcceptSuggestion() =>
        ShowSuggestions && _matchedSuggestions.Count > 0 && _value.Count > 0;

    private void UpdateSuggestions()
    {
        if (!ShowSuggestions || _value.Count == 0 || _suggestions.Count == 0)
        {
            _matchedSuggestions = [];
            _currentSuggestionIndex = 0;
            return;
        }

        var prefix = Value;
        _matchedSuggestions = _suggestions
            .Where(s =>
            {
                var str = RunesToString(s);
                return str.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) && str.Length > prefix.Length;
            })
            .ToList();
        _currentSuggestionIndex = 0;
    }

    private void NextSuggestion()
    {
        if (_matchedSuggestions.Count == 0) return;
        _currentSuggestionIndex = (_currentSuggestionIndex + 1) % _matchedSuggestions.Count;
    }

    private void PrevSuggestion()
    {
        if (_matchedSuggestions.Count == 0) return;
        _currentSuggestionIndex = (_currentSuggestionIndex - 1 + _matchedSuggestions.Count) % _matchedSuggestions.Count;
    }

    private void UpdateVirtualCursorStyle()
    {
        _virtualCursor.Style = new Style().Foreground(_styles.Cursor.Color);
        _virtualCursor.BlinkSpeed = _styles.Cursor.BlinkSpeed;
        _virtualCursor.SetMode(_styles.Cursor.Blink ? CursorMode.Blink : CursorMode.Static);
    }

    private string EchoTransform(IEnumerable<Rune> runes) => EchoMode switch
    {
        EchoMode.Password => new string(EchoCharacter.ToString()[0], runes.Count()),
        EchoMode.None => string.Empty,
        _ => RunesToString(runes),
    };

    private static int RuneDisplayWidth(Rune r) =>
        DisplayWidth.RuneWidth(r);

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
