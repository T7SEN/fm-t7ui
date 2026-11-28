// SPDX-License-Identifier: GPL-3.0-only
using System.Text;

namespace T7UI.Core.MergedTechnicals;

/// <summary>
/// Turns a row's displayed attribute name into the key it is ordered by (REQ-PLAYER-03): rich
/// text tags such as &lt;b&gt; or &lt;color=#fff&gt; are taken out and the ends trimmed. The
/// name is only ever compared, never parsed for a value (REQ-CORE-06).
/// </summary>
public static class NameKey
{
    /// <summary>The key, or null when nothing readable is left (the row has no name yet).</summary>
    public static string? Clean(string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return null;
        }

        string plain = text.IndexOf('<', StringComparison.Ordinal) < 0 ? text : StripTags(text);
        string key = plain.Trim();
        return key.Length == 0 ? null : key;
    }

    // A tag runs from '<' to the next '>'; a '<' with no '>' after it is kept as written.
    private static string StripTags(string text)
    {
        StringBuilder plain = new(text.Length);
        int i = 0;
        while (i < text.Length)
        {
            char c = text[i];
            if (c == '<')
            {
                int close = text.IndexOf('>', i + 1);
                if (close > i)
                {
                    i = close + 1;
                    continue;
                }
            }

            _ = plain.Append(c);
            i++;
        }

        return plain.ToString();
    }
}
