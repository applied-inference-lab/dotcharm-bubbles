using DotCharm.BubbleTea;

namespace DotCharm.Bubbles.Key;

/// <summary>
/// Help information for a given keybinding.
/// </summary>
public readonly record struct KeyHelp(string Key = "", string Desc = "");

/// <summary>
/// Describes a set of keybindings and, optionally, their associated help text.
/// </summary>
public sealed class KeyBinding
{
    private string[]? _keys;
    private KeyHelp _help;
    private bool _disabled;

    public KeyBinding() { }

    public KeyBinding(params Action<KeyBinding>[] opts)
    {
        foreach (var opt in opts)
        {
            opt(this);
        }
    }

    public static KeyBinding New(params Action<KeyBinding>[] opts) => new(opts);

    public static Action<KeyBinding> WithKeys(params string[] keys) =>
        b => b._keys = keys;

    public static Action<KeyBinding> WithHelp(string key, string desc) =>
        b => b._help = new KeyHelp(key, desc);

    public static Action<KeyBinding> WithDisabled() =>
        b => b._disabled = true;

    public void SetKeys(params string[] keys) => _keys = keys;

    public IReadOnlyList<string> Keys => _keys ?? [];

    public void SetHelp(string key, string desc) => _help = new KeyHelp(key, desc);

    public KeyHelp Help => _help;

    /// <summary>
    /// Returns whether the keybinding is enabled. Disabled or unbound keybindings
    /// return false and are excluded from matching and help views.
    /// </summary>
    public bool Enabled => !_disabled && _keys is not null;

    public void SetEnabled(bool enabled) => _disabled = !enabled;

    public void Unbind()
    {
        _keys = null;
        _help = default;
    }

    public bool Matches(KeyPressMsg msg) => KeyMatcher.Matches(msg, this);

    public KeyBinding Clone()
    {
        var copy = new KeyBinding
        {
            _keys = _keys is null ? null : [.. _keys],
            _help = _help,
            _disabled = _disabled,
        };
        return copy;
    }
}

/// <summary>
/// Helper for matching <see cref="KeyPressMsg"/> or key strings against <see cref="KeyBinding"/> instances.
/// </summary>
public static class KeyMatcher
{
    public static bool Matches(KeyPressMsg msg, params ReadOnlySpan<KeyBinding> bindings) =>
        Matches(msg.String(), bindings);

    public static bool Matches(string keyString, params ReadOnlySpan<KeyBinding> bindings)
    {
        foreach (var binding in bindings)
        {
            if (!binding.Enabled)
            {
                continue;
            }

            foreach (var v in binding.Keys)
            {
                if (string.Equals(keyString, v, StringComparison.Ordinal))
                {
                    return true;
                }
            }
        }
        return false;
    }
}
