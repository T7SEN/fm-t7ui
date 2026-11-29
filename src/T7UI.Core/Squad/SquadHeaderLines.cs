// SPDX-License-Identifier: GPL-3.0-only
using System.Globalization;

namespace T7UI.Core.Squad;

/// <summary>
/// The full headers' log lines (REQ-SQUAD-05): one when installed, one per column the first time
/// its full name shows, one per live switch, removal or stop with counts, and a warning once for
/// each limit. Never one per row or per frame. Every game text is cut to one line and numbers are
/// written the same in every culture.
/// </summary>
public static class SquadHeaderLines
{
    private const string Prefix = "T7UI squad-condition ";
    private const int PartLength = 80;

    /// <summary>The line written once the patches are in place.</summary>
    public static string Installed()
    {
        return Prefix + "full headers installed: postfixes on SI.Bindable.StreamedTable.BindHeader, OnAttachToPanel and "
            + "OnDetachFromPanel, and StreamedTable.Header.SetText; target columns show the game's full column names";
    }

    /// <summary>Once per table kind and column: the full name the header shows, with the game's id and both texts.</summary>
    public static string Applied(SquadTableKind kind, string? columnId, string? template, int nameId, string? name, string? gameText)
    {
        return string.Format(
            CultureInfo.InvariantCulture,
            Prefix + "full header applied: {0} column {1} (cell {2}) shows text id {3} \"{4}\" in place of \"{5}\"",
            kind,
            Part(columnId),
            Part(template),
            nameId,
            Part(name),
            Part(gameText));
    }

    /// <summary>The first walk after the install: the tables already on screen.</summary>
    public static string FirstWalk(int headers, int tables, int failed)
    {
        return Counted("full headers on the open screens: " + LogText.Count(headers, "header") + " in " + LogText.Count(tables, "table"), failed);
    }

    /// <summary>A live switch-on.</summary>
    public static string SwitchedOn(int headers, int tables, int failed)
    {
        return Counted("full headers switched on live: " + LogText.Count(headers, "header") + " in " + LogText.Count(tables, "table"), failed);
    }

    /// <summary>A live switch-off.</summary>
    public static string SwitchedOff(int headers, int failed)
    {
        return Counted("full headers switched off live: " + LogText.Count(headers, "header") + " back to the game's text", failed);
    }

    /// <summary>The removal after the fail-safe switched squad-condition off.</summary>
    public static string Removed(int headers, int failed)
    {
        return Counted("full headers removed: " + LogText.Count(headers, "header") + " back to the game's text", failed);
    }

    /// <summary>
    /// Once per session: the fail-safe stopped one of the full headers' own tools, so the headers
    /// stop while the squad-condition cells go on (headers are an optional place).
    /// </summary>
    public static string Stopped(string? tool, int headers, int failed)
    {
        string line = string.Format(
            CultureInfo.InvariantCulture,
            Prefix + "full headers stopped: {0} stopped after repeated errors; {1} back to the game's text; the cells go on",
            Part(tool),
            LogText.Count(headers, "header"));
        return failed > 0
            ? line + string.Format(CultureInfo.InvariantCulture, "; {0} failed", failed)
            : line;
    }

    /// <summary>Once per id: the game has no text for the full name, so the header keeps the game's text.</summary>
    public static string NameMissing(SquadTableKind kind, string? columnId, int nameId)
    {
        return string.Format(
            CultureInfo.InvariantCulture,
            Prefix + "full header kept: text id {0} for {1} column {2} has no translated text",
            nameId,
            kind,
            Part(columnId));
    }

    /// <summary>Once per target column: a bound header never had its text or cell template, so it keeps the game's text.</summary>
    public static string NotReady(SquadTableKind kind, string? columnId, int frames)
    {
        return string.Format(
            CultureInfo.InvariantCulture,
            Prefix + "full header kept: {0} column {1} had no header text or cell template after {2} frames",
            kind,
            Part(columnId),
            frames);
    }

    /// <summary>Once per session: the table limit was reached.</summary>
    public static string TablesFull(int max)
    {
        return string.Format(
            CultureInfo.InvariantCulture,
            Prefix + "full headers table limit reached: {0} live squad and tactics tables; further tables keep the game's headers",
            max);
    }

    /// <summary>Once per session: the header limit was reached.</summary>
    public static string HeadersFull(int max)
    {
        return string.Format(
            CultureInfo.InvariantCulture,
            Prefix + "full headers limit reached: {0} headers; further headers keep the game's text",
            max);
    }

    private static string Counted(string text, int failed)
    {
        string line = Prefix + text;
        return failed > 0
            ? line + string.Format(CultureInfo.InvariantCulture, "; {0} failed", failed)
            : line;
    }

    private static string Part(string? text)
    {
        return LogText.OneLine(text, PartLength);
    }
}
