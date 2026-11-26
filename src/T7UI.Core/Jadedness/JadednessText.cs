// SPDX-License-Identifier: GPL-3.0-only
using System.Globalization;
using System.Text;

namespace T7UI.Core.Jadedness;

/// <summary>Formats the jadedness proof's values and log lines.</summary>
public static class JadednessText
{
    /// <summary>What the log shows for a value that could not be read: never 0 or a guess.</summary>
    public const string Unknown = "?";

    private const int MaxNameLength = 60;
    private const int MaxValueLength = 40;

    /// <summary>A signed whole number, the same in every culture.</summary>
    public static string WholeSigned(long value)
    {
        return value.ToString(CultureInfo.InvariantCulture);
    }

    /// <summary>An unsigned whole number, the same in every culture.</summary>
    public static string WholeUnsigned(ulong value)
    {
        return value.ToString(CultureInfo.InvariantCulture);
    }

    /// <summary>A number with a fraction, up to three decimals; not a number reads as unknown.</summary>
    public static string Fraction(double value)
    {
        return double.IsNaN(value) || double.IsInfinity(value)
            ? Unknown
            : value.ToString("0.###", CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// The line for one player:
    /// "T7UI jadedness &lt;name&gt;: fatigue &lt;v&gt; matchload &lt;v&gt; workload &lt;v&gt; condition &lt;v&gt; sharpness &lt;v&gt;".
    /// A missing name or value is written as "?".
    /// </summary>
    public static string Line(IReadOnlyList<string?> values)
    {
        ArgumentNullException.ThrowIfNull(values);

        if (values.Count != JadednessFields.Count)
        {
            throw new ArgumentException($"Expected {JadednessFields.Count} values.", nameof(values));
        }

        StringBuilder line = new(128);
        _ = line.Append("T7UI jadedness ").Append(Part(values[JadednessFields.Name], MaxNameLength)).Append(':');
        for (int field = JadednessFields.Name + 1; field < JadednessFields.Count; field++)
        {
            _ = line.Append(' ').Append(JadednessFields.Label(field)).Append(' ').Append(Part(values[field], MaxValueLength));
        }

        return line.ToString();
    }

    private static string Part(string? text, int maxLength)
    {
        string part = LogText.OneLine(text, maxLength);
        return part.Length == 0 ? Unknown : part;
    }
}
