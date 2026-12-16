using DotCharm.Bubbles.Internal;
using DotCharm.BubbleTea;
using DotCharm.Lipgloss;

namespace DotCharm.Bubbles.Cursor;

/// <summary>
/// Describes the behavior of the virtual cursor.
/// </summary>
public enum CursorMode
{
    Blink = 0,
    Static = 1,
    Hide = 2,
}

internal sealed record CursorInitialBlinkMsg : IMsg;

public sealed record CursorBlinkMsg(int Id, int Tag) : IMsg;

internal sealed record CursorBlinkCanceledMsg : IMsg;

/// <summary>
/// Virtual cursor model supporting blink, static, and hidden modes.
/// </summary>
public sealed class CursorModel
{
    private static readonly TimeSpan DefaultBlinkSpeed = TimeSpan.FromMilliseconds(530);

    private string _char = string.Empty;
    private readonly int _id = IdGenerator.Next();
    private bool _focus;
    private int _blinkTag;
    private CancellationTokenSource? _blinkCts;
    private CursorMode _mode = CursorMode.Blink;

    public Style Style { get; set; } = new();
    public Style TextStyle { get; set; } = new();
    public TimeSpan BlinkSpeed { get; set; } = DefaultBlinkSpeed;
    public bool IsBlinked { get; set; } = true;

    public CursorMode Mode => _mode;

    public static CursorModel New() => new();

    public (CursorModel Model, Cmd? Command) Update(IMsg msg)
    {
        switch (msg)
        {
            case CursorInitialBlinkMsg:
                if (_mode != CursorMode.Blink || !_focus)
                {
                    return (this, null);
                }
                return (this, Blink());

            case FocusMsg:
                return (this, Focus());

            case BlurMsg:
                Blur();
                return (this, null);

            case CursorBlinkMsg blink:
                if (_mode != CursorMode.Blink || !_focus)
                {
                    return (this, null);
                }
                if (blink.Id != _id || blink.Tag != _blinkTag)
                {
                    return (this, null);
                }
                IsBlinked = !IsBlinked;
                return (this, Blink());

            case CursorBlinkCanceledMsg:
                return (this, null);

            default:
                return (this, null);
        }
    }

    public Cmd? SetMode(CursorMode mode)
    {
        if (mode < CursorMode.Blink || mode > CursorMode.Hide)
        {
            return null;
        }
        _mode = mode;
        IsBlinked = _mode == CursorMode.Hide || !_focus;
        return mode == CursorMode.Blink ? InitialBlink : null;
    }

    public Cmd? Blink()
    {
        if (_mode != CursorMode.Blink)
        {
            return null;
        }

        _blinkCts?.Cancel();
        _blinkCts?.Dispose();
        var cts = new CancellationTokenSource();
        _blinkCts = cts;

        var tag = ++_blinkTag;
        var blinkMsg = new CursorBlinkMsg(_id, tag);
        var delay = BlinkSpeed;
        var token = cts.Token;

        return () =>
        {
            if (token.WaitHandle.WaitOne(delay))
            {
                return new CursorBlinkCanceledMsg();
            }
            return blinkMsg;
        };
    }

    public static IMsg InitialBlink() => new CursorInitialBlinkMsg();

    public Cmd? Focus()
    {
        _focus = true;
        IsBlinked = _mode == CursorMode.Hide;
        if (_mode == CursorMode.Blink)
        {
            return Blink();
        }
        return null;
    }

    public void Blur()
    {
        _focus = false;
        IsBlinked = true;
        _blinkCts?.Cancel();
    }

    public void SetChar(string ch) => _char = ch;

    public string View()
    {
        if (IsBlinked)
        {
            return TextStyle.Inline(true).Render(_char);
        }
        return Style.Inline(true).Reverse(true).Render(_char);
    }
}
