using System.Globalization;
using System.Text;
using DotCharm.Lipgloss.Ansi;

namespace DotCharm.Bubbles.Internal;

internal static class AnsiText
{
    /// <summary>
    /// Cuts an ANSI-formatted string to display columns [left, right), preserving active SGR sequences.
    /// </summary>
    public static string Cut(string text, int left, int right)
    {
        if (string.IsNullOrEmpty(text) || right <= left)
        {
            return string.Empty;
        }

        var sb = new StringBuilder();
        var activeEscapes = new List<string>();
        var col = 0;
        var started = false;
        var i = 0;

        while (i < text.Length)
        {
            var escLen = AnsiEscape.MatchEscapeSequence(text, i);
            if (escLen > 0)
            {
                var seq = text.Substring(i, escLen);
                if (seq == "\x1b[0m" || seq == "\x1b[m")
                {
                    activeEscapes.Clear();
                }
                else
                {
                    activeEscapes.Add(seq);
                }

                if (started && col < right)
                {
                    sb.Append(seq);
                }

                i += escLen;
                continue;
            }

            var elemLen = StringInfo.GetNextTextElementLength(text, i);
            var grapheme = text.AsSpan(i, elemLen);
            var gw = DisplayWidth.GraphemeWidth(grapheme);

            if (col >= right)
            {
                break;
            }

            if (col + gw > left)
            {
                if (!started)
                {
                    started = true;
                    foreach (var esc in activeEscapes)
                    {
                        sb.Append(esc);
                    }
                }

                if (col >= left && col + gw <= right)
                {
                    sb.Append(grapheme);
                }
                else
                {
                    // Wide character straddling a cut boundary -> pad with space
                    var overlap = Math.Min(col + gw, right) - Math.Max(col, left);
                    for (var s = 0; s < overlap; s++)
                    {
                        sb.Append(' ');
                    }
                }
            }

            col += gw;
            i += elemLen;
        }

        if (started && activeEscapes.Count > 0)
        {
            sb.Append("\x1b[0m");
        }

        return sb.ToString();
    }
}
