using System.Text;

namespace DotCharm.Bubbles.Internal;

/// <summary>
/// Sanitizes incoming runes/text by removing control characters and optionally
/// replacing newlines and tabs.
/// </summary>
internal sealed class RuneSanitizer
{
    private readonly Rune[] _replaceNewline;
    private readonly Rune[] _replaceTab;

    public RuneSanitizer(string replaceNewline = "\n", string replaceTab = "    ")
    {
        _replaceNewline = replaceNewline.EnumerateRunes().ToArray();
        _replaceTab = replaceTab.EnumerateRunes().ToArray();
    }

    public List<Rune> Sanitize(ReadOnlySpan<Rune> runes)
    {
        var result = new List<Rune>(runes.Length);
        foreach (var r in runes)
        {
            if (r == Rune.ReplacementChar)
            {
                continue;
            }

            if (r.Value is '\r' or '\n')
            {
                result.AddRange(_replaceNewline);
            }
            else if (r.Value == '\t')
            {
                result.AddRange(_replaceTab);
            }
            else if (!Rune.IsControl(r))
            {
                result.Add(r);
            }
        }
        return result;
    }

    public List<Rune> Sanitize(string text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return [];
        }

        var result = new List<Rune>(text.Length);
        foreach (var r in text.EnumerateRunes())
        {
            if (r == Rune.ReplacementChar)
            {
                continue;
            }

            if (r.Value is '\r' or '\n')
            {
                result.AddRange(_replaceNewline);
            }
            else if (r.Value == '\t')
            {
                result.AddRange(_replaceTab);
            }
            else if (!Rune.IsControl(r))
            {
                result.Add(r);
            }
        }
        return result;
    }
}
