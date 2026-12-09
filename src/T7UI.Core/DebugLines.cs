// SPDX-License-Identifier: GPL-3.0-only
using System.Globalization;
using System.Text;

namespace T7UI.Core;

/// <summary>
/// The extra lines General.DebugLog writes to LogOutput.log for issue reports (REQ-SET-05).
/// Every line starts "T7UI {feature} debug: ", so they are easy to find. The plugin writes them
/// at Info level only while DebugLog is on, because BepInEx leaves Debug lines out of the log by
/// default. Short parts go through <see cref="LogText.OneLine"/>; a full text keeps its line
/// breaks through <see cref="LogText.Bounded"/>, at most <see cref="MaxFullText"/> characters.
/// </summary>
public static class DebugLines
{
    /// <summary>The longest full text (for example an exception with its stack trace) one entry carries.</summary>
    public const int MaxFullText = 4000;

    /// <summary>The longest list path a table line carries.</summary>
    public const int MaxPath = 80;

    /// <summary>The longest text a fact line carries.</summary>
    public const int MaxFact = 500;

    private const string NoneText = "none";

    /// <summary>"T7UI {feature} debug: ", the start of every debug line.</summary>
    public static string Prefix(string feature)
    {
        return "T7UI " + feature + " debug: ";
    }

    /// <summary>
    /// One counted error of the fail-safe with its full text, for example
    /// "T7UI squad-condition debug: error 2 of 3, full text:\nSystem.InvalidOperationException: ...".
    /// </summary>
    public static string GuardDetail(string feature, int n, int threshold, string? fullText)
    {
        return Prefix(feature) + "error " + n.ToString(CultureInfo.InvariantCulture)
            + " of " + threshold.ToString(CultureInfo.InvariantCulture)
            + ", full text:\n" + LogText.Bounded(fullText, MaxFullText);
    }

    /// <summary>A failed install with its full text: "T7UI {feature} debug: install failed, full text:\n...".</summary>
    public static string InstallDetail(string feature, string? fullText)
    {
        return Prefix(feature) + "install failed, full text:\n" + LogText.Bounded(fullText, MaxFullText);
    }

    /// <summary>
    /// A real change of a feature's shown health, for example
    /// "T7UI jadedness debug: health now off" or
    /// "T7UI jadedness debug: health now disabled: InvalidOperationException: T7UI test throw".
    /// A null or blank reason adds nothing.
    /// </summary>
    public static string HealthChanged(string feature, string kindWord, string? reason)
    {
        string line = Prefix(feature) + "health now " + kindWord;
        return string.IsNullOrWhiteSpace(reason) ? line : line + ": " + LogText.OneLine(reason);
    }

    /// <summary>A table the engine left alone: "T7UI {feature} debug: table ignored, list {path}", the path cut at <see cref="MaxPath"/>.</summary>
    public static string TableIgnored(string feature, string? path)
    {
        return Prefix(feature) + "table ignored, list " + LogText.OneLine(path, MaxPath);
    }

    /// <summary>
    /// Running counters in the order given, for example
    /// "T7UI squad-cells debug: counts: tables 3, ignored 1, cells failed 0". No pairs reads
    /// "counts: none".
    /// </summary>
    public static string Counts(string feature, params (string Name, int Value)[] counts)
    {
        StringBuilder line = new(Prefix(feature));
        _ = line.Append("counts: ");
        if (counts is null || counts.Length == 0)
        {
            return line.Append(NoneText).ToString();
        }

        for (int i = 0; i < counts.Length; i++)
        {
            if (i > 0)
            {
                _ = line.Append(", ");
            }

            _ = line.Append(counts[i].Name).Append(' ').Append(counts[i].Value.ToString(CultureInfo.InvariantCulture));
        }

        return line.ToString();
    }

    /// <summary>
    /// An exception a catch block kept from the game, for example
    /// "T7UI squad-cells debug: WalkPanels caught NullReferenceException: Object reference not set".
    /// </summary>
    public static string Caught(string feature, string site, string exceptionType, string? message)
    {
        return Prefix(feature) + site + " caught " + exceptionType + ": " + LogText.OneLine(message);
    }

    /// <summary>A finding from a live screen: "T7UI {feature} debug: {text}", the text on one line, cut at <see cref="MaxFact"/>.</summary>
    public static string Fact(string feature, string? text)
    {
        return Prefix(feature) + LogText.OneLine(text, MaxFact);
    }
}
