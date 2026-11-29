// SPDX-License-Identifier: GPL-3.0-only
using System.Globalization;

using T7UI.Core.StaffTable;

namespace T7UI.Core.StaffSearch;

/// <summary>
/// The staff search filters' log lines: one when installed, one per place the first time a range
/// shows, and, while General.DebugLog is on, the facts the in-game rounds confirm as
/// "T7UI staff-search debug: filters ..." lines (REQ-SET-05). Never one per row. Every part is
/// cut to one line.
/// </summary>
public static class StaffFilterLines
{
    private const string Prefix = "T7UI staff-search ";
    private const string FactStart = "filters ";
    private const int PartLength = 80;

    /// <summary>The line written once the patches are in place.</summary>
    public static string Installed()
    {
        return Prefix + "filters installed: postfixes on SI.Bindable.SIDropdown.BindToData, OnPreviewElementCreated and "
            + "OnDetachFromPanel, StreamedDropdownList.OnBindItem and OnUnbindItem, and the SIText value callback; "
            + "staff attribute levels show number ranges";
    }

    /// <summary>Once per place: the dropdown that matched the gate and the paths that matched.</summary>
    public static string GateMatched(FilterPlace place, string? dropdownName, string? selectionPath, string? listPath)
    {
        return Prefix + "filters gate matched for " + FilterLevelGate.Name(place) + ": dropdown #" + Part(dropdownName, "(unnamed)")
            + ", selection " + Part(selectionPath, "(none)") + ", list " + Part(listPath, "(no list)");
    }

    /// <summary>Once per session: a rule row value dropdown outside the attribute rule list keeps the game's words.</summary>
    public static string GateRejected(string? selectionPath, string? listPath)
    {
        return Prefix + "filters gate: selection " + Part(selectionPath, "(none)") + " in list " + Part(listPath, "(no list)")
            + " is not a staff attribute level; it keeps the game's words";
    }

    /// <summary>Once per place: the open level list's rows were found.</summary>
    public static string ListMatched(FilterPlace place)
    {
        return Prefix + "filters gate matched the level list rows of " + FilterLevelGate.Name(place);
    }

    /// <summary>The first time a range shows in a place.</summary>
    public static string Applied(FilterPlace place)
    {
        return Prefix + "applied: number ranges on the " + FilterLevelGate.Name(place) + " level filters";
    }

    /// <summary>Once per session: the game's band words and ranges were read.</summary>
    public static string WordsRead(int bands, int words, string? lowestLevelWord, string? ranges)
    {
        return Fact(string.Format(
            CultureInfo.InvariantCulture,
            "{0}, {1} read from the game; lowest level word \"{2}\"; ranges {3}",
            LogText.Count(bands, "band"),
            LogText.Count(words, "distinct level word"),
            Part(lowestLevelWord, string.Empty),
            Part(ranges, "(none)")));
    }

    /// <summary>Once per session: the game's bands differ from the copy of the 27.1.1 table; the ranges follow the game.</summary>
    public static string BandsDiffer(string? ranges)
    {
        return Fact("the game's level bands " + Part(ranges, "(none)")
            + " differ from the 27.1.1 table; the ranges shown follow the game");
    }

    /// <summary>Once per session: the game's bands for 1 to 20 are not one unbroken run each, so every level keeps its word.</summary>
    public static string BandsUnreadable(string? bands)
    {
        // A warning every user sees: the filters fall back to the game's words.
        return Prefix + "filters: the game's bands for the values 1 to 20 (" + Part(bands, "(none)")
            + ") cannot be shown as ranges; level filters keep the game's words";
    }

    /// <summary>Once per selection path: a dropdown inside the attribute rule list, and whether the gate matched it.</summary>
    public static string RuleListDropdown(string? dropdownName, string? selectionPath, string? listPath, bool matched)
    {
        return Fact("dropdown #" + Part(dropdownName, "(unnamed)") + " in list " + Part(listPath, "(no list)")
            + " has selection " + Part(selectionPath, "(none)") + "; gate " + (matched ? "matched" : "did not match"));
    }

    /// <summary>Once per session: the game's band words could not be read yet.</summary>
    public static string WordsMissing()
    {
        return Fact("the level words are not loaded yet; level filters keep the game's words until they are");
    }

    /// <summary>Once per session: more level texts at once than the cap; all were given back their words.</summary>
    public static string Overflow(int cap)
    {
        return string.Format(
            CultureInfo.InvariantCulture,
            Prefix + "filters tracked {0} level texts at once; all went back to the game's words and are tracked again at their next bind",
            cap);
    }

    /// <summary>A live switch change of the filters.</summary>
    public static string SwitchedLive(bool on, int texts)
    {
        return string.Format(
            CultureInfo.InvariantCulture,
            Prefix + "filters switched {0} live: {1} level text{2}",
            on ? "on" : "off",
            texts,
            texts == 1 ? string.Empty : "s");
    }

    // "T7UI staff-search debug: filters {text}", written only while General.DebugLog is on.
    private static string Fact(string text)
    {
        return DebugLines.Fact(StaffFeatures.SearchId, FactStart + text);
    }

    private static string Part(string? text, string empty)
    {
        string line = LogText.OneLine(text, PartLength);
        return line.Length == 0 ? empty : line;
    }
}
