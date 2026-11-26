// SPDX-License-Identifier: GPL-3.0-only
using System.Globalization;
using System.Text;

namespace T7UI.Core;

/// <summary>
/// Text for the developer UI tree dump: one line per element, indented two spaces per level
/// after the depth number, with empty parts left out.
/// </summary>
public static class UiDumpFormat
{
    private const int MaxTextLength = 200;

    /// <summary>One dump line: depth, type, #name, .classes, child count, text and binding.</summary>
    public static string Line(int depth, string type, string? name, IReadOnlyList<string> classes, string? text, int childCount, string? binding)
    {
        StringBuilder line = new(64);
        _ = line.Append(depth.ToString(CultureInfo.InvariantCulture))
            .Append(' ')
            .Append(' ', Math.Max(0, depth) * 2)
            .Append(type);

        if (!string.IsNullOrWhiteSpace(name))
        {
            _ = line.Append(" #").Append(name);
        }

        if (classes.Count > 0)
        {
            _ = line.Append(' ');
            foreach (string cls in classes)
            {
                _ = line.Append('.').Append(cls);
            }
        }

        _ = line.Append(" children=").Append(childCount.ToString(CultureInfo.InvariantCulture));

        if (!string.IsNullOrWhiteSpace(text))
        {
            _ = line.Append(" text=\"")
                .Append(LogText.OneLine(text, MaxTextLength).Replace("\"", "\\\"", StringComparison.Ordinal))
                .Append('"');
        }

        if (!string.IsNullOrWhiteSpace(binding))
        {
            _ = line.Append(" bind=").Append(LogText.OneLine(binding, MaxTextLength));
        }

        return line.ToString();
    }

    /// <summary>The dump file name for a local time, for example dump-20261126-021503.txt.</summary>
    public static string FileName(DateTime localTime)
    {
        return "dump-" + localTime.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture) + ".txt";
    }
}
