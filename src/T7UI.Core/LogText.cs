// SPDX-License-Identifier: GPL-3.0-only
using System.Text;

namespace T7UI.Core;

/// <summary>Turns any text into a single, bounded log line.</summary>
public static class LogText
{
    /// <summary>The longest message part of a log line, so a stack trace never floods the log.</summary>
    public const int DefaultMaxLength = 300;

    private const string CutMarker = "...";

    /// <summary>
    /// Collapses every run of line breaks, tabs and spaces into one space, trims the ends and cuts
    /// text longer than <paramref name="maxLength"/>, ending it with "...". Null becomes empty.
    /// </summary>
    public static string OneLine(string? text, int maxLength = DefaultMaxLength)
    {
        if (string.IsNullOrEmpty(text))
        {
            return string.Empty;
        }

        StringBuilder line = new(Math.Min(text.Length, maxLength));
        bool pendingSpace = false;
        foreach (char c in text)
        {
            if (char.IsWhiteSpace(c))
            {
                pendingSpace = line.Length > 0;
                continue;
            }

            if (pendingSpace)
            {
                _ = line.Append(' ');
                pendingSpace = false;
            }

            _ = line.Append(c);
        }

        if (line.Length > maxLength && maxLength > CutMarker.Length)
        {
            line.Length = maxLength - CutMarker.Length;
            _ = line.Append(CutMarker);
        }

        return line.ToString();
    }
}
