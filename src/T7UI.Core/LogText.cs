// SPDX-License-Identifier: GPL-3.0-only
using System.Globalization;
using System.Text;

namespace T7UI.Core;

/// <summary>
/// Turns any text into a single, bounded log line, or a bounded block for the debug log, and
/// writes the counts in log lines.
/// </summary>
public static class LogText
{
    /// <summary>The longest message part of a log line, so a stack trace never floods the log.</summary>
    public const int DefaultMaxLength = 300;

    private const string CutMarker = "...";

    /// <summary>
    /// A count and its noun, written the same in every culture: "1 cell", "0 cells", "12 cells".
    /// Every other count than 1 adds "s" to the noun, so pass a noun with a regular plural.
    /// </summary>
    public static string Count(int count, string noun)
    {
        return Count(count, noun, noun + "s");
    }

    /// <summary>
    /// A count and its noun for a noun whose plural is not the noun plus "s", for example
    /// "1 property" and "4 properties".
    /// </summary>
    public static string Count(int count, string one, string many)
    {
        return count.ToString(CultureInfo.InvariantCulture) + " " + OneOrMany(count, one, many);
    }

    /// <summary>
    /// <paramref name="one"/> for a count of 1, <paramref name="many"/> for every other count:
    /// the words after a count that agree with it, such as "was" and "were".
    /// </summary>
    public static string OneOrMany(int count, string one, string many)
    {
        return count == 1 ? one : many;
    }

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

    /// <summary>
    /// Keeps the line breaks of a longer text, such as a full exception for the debug log:
    /// "\r\n" and a lone "\r" become "\n", white space at the end is trimmed, and text longer
    /// than <paramref name="maxLength"/> characters is cut to that length, ending it with "...".
    /// Null becomes empty.
    /// </summary>
    public static string Bounded(string? text, int maxLength)
    {
        if (string.IsNullOrEmpty(text))
        {
            return string.Empty;
        }

        int limit = Math.Max(maxLength, 0);
        StringBuilder block = new(Math.Min(text.Length, limit));
        bool stopped = false;
        for (int i = 0; i < text.Length; i++)
        {
            char c = text[i];
            if (c == '\r')
            {
                // "\r\n" gives one "\n" when the "\n" comes round; a lone "\r" gives one now.
                if (i + 1 >= text.Length || text[i + 1] != '\n')
                {
                    _ = block.Append('\n');
                }

                continue;
            }

            _ = block.Append(c);

            // Stop early on a huge text: a few characters over is enough to know it is cut.
            if (block.Length > limit + CutMarker.Length)
            {
                stopped = true;
                break;
            }
        }

        int end = block.Length;
        while (end > 0 && char.IsWhiteSpace(block[end - 1]))
        {
            end--;
        }

        block.Length = end;
        if (!stopped && block.Length <= limit)
        {
            return block.ToString();
        }

        // Cut: the marker shows the text went on, unless the limit is too small to hold it.
        if (limit <= CutMarker.Length)
        {
            block.Length = Math.Min(block.Length, limit);
            return block.ToString();
        }

        block.Length = Math.Min(block.Length, limit - CutMarker.Length);
        _ = block.Append(CutMarker);
        return block.ToString();
    }
}
