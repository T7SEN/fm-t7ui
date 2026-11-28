// SPDX-License-Identifier: GPL-3.0-only
using System.Globalization;

namespace T7UI.Core.StaffTable;

/// <summary>
/// The staff cell engine's log lines: one when installed, one per feature and place the first
/// time it applies, one per live switch or screen change and per colour change, and, while
/// General.DebugLog is on, the facts the in-game rounds confirm. Never one per cell or row.
/// Every part is cut to one line (coding patterns section 8).
/// </summary>
public static class StaffCellLines
{
    /// <summary>The name the engine's own lines and tools use for the two staff features together.</summary>
    public const string EngineId = "staff-cells";

    private const int PartLength = 80;

    /// <summary>The line written once the patches are in place.</summary>
    public static string Installed(bool dataTables, bool scoutCells)
    {
        return "T7UI " + EngineId + " installed: prefix on SI.Bindable.SIText.BindToData; postfixes on the SIText value callback, "
            + "StreamedTable.CreateRowCell, OnAttachToPanel and OnDetachFromPanel; data-table cells "
            + OnOff(dataTables) + ", scout cells " + OnOff(scoutCells);
    }

    /// <summary>
    /// The first time a feature applies to a staff table. With <paramref name="screenKey"/> (given
    /// while General.DebugLog is on) the line ends with the table's screen, for example ", screen ClubStaff".
    /// </summary>
    public static string AppliedTable(string featureId, string? tableName, string? listPath, string? factoryName, int staffColumns, string? screenKey = null)
    {
        string line = string.Format(
            CultureInfo.InvariantCulture,
            "T7UI {0} applied: table {1} on {2} ({3}, {4} staff column{5})",
            Part(featureId, "?"),
            Part(tableName, "(unnamed)"),
            Part(listPath, "(no list)"),
            Part(factoryName, "unknown factory"),
            staffColumns,
            staffColumns == 1 ? string.Empty : "s");
        return string.IsNullOrEmpty(screenKey) ? line : line + ", screen " + Part(screenKey, "?");
    }

    /// <summary>
    /// A live change of one screen switch (REQ-SET-04), for example
    /// "T7UI staff-numbers screen StaffProfile switched off live: 12 cells restored" or
    /// "T7UI staff-numbers screen StaffProfile switched on live: 12 cells".
    /// </summary>
    public static string ScreenSwitched(string featureId, string screenKey, bool on, int cells)
    {
        return string.Format(
            CultureInfo.InvariantCulture,
            "T7UI {0} screen {1} switched {2} live: {3} cell{4}{5}",
            Part(featureId, "?"),
            Part(screenKey, "?"),
            on ? "on" : "off",
            cells,
            cells == 1 ? string.Empty : "s",
            on ? string.Empty : " restored");
    }

    /// <summary>A preset or colour override change reached the staff numbers already shown (REQ-COL-02, REQ-COL-03).</summary>
    public static string ColoursUpdated(int recoloured)
    {
        return string.Format(
            CultureInfo.InvariantCulture,
            "T7UI {0} colours updated: {1} shown number{2} recoloured",
            EngineId,
            recoloured,
            recoloured == 1 ? string.Empty : "s");
    }

    /// <summary>Once per session: the game's word collection could not be read, so cells without a number keep the game's binding.</summary>
    public static string WordCollectionUnreadable(string detail)
    {
        return "T7UI " + EngineId + " word collection could not be read: " + LogText.OneLine(detail);
    }

    /// <summary>The colour cache reached its limit; further numbers keep the game's colour until cells are let go.</summary>
    public static string ColourLinksFull(int cap)
    {
        return string.Format(
            CultureInfo.InvariantCulture,
            "T7UI {0} colour limit reached: {1} coloured numbers at once; further numbers keep the game's colour",
            EngineId,
            cap);
    }

    /// <summary>
    /// Once per session: a walk could not finish one staff table; the other tables were still
    /// walked, for example "T7UI staff-numbers could not walk table StaffTable (NullReferenceException); ...".
    /// </summary>
    public static string TableWalkFailed(string featureId, string? tableName, string errorType)
    {
        return "T7UI " + Part(featureId, "?") + " could not walk table " + Part(tableName, "(unnamed)")
            + " (" + Part(errorType, "unknown error") + "); the other tables were walked and its cells change at their next build";
    }

    /// <summary>The first time a feature applies to a place outside tables, for example "profile cells".</summary>
    public static string AppliedPlace(string featureId, string place)
    {
        return "T7UI " + Part(featureId, "?") + " applied: " + Part(place, "?");
    }

    /// <summary>An optional place that could not be resolved; the rest of the feature still runs.</summary>
    public static string PlaceSkipped(string featureId, string place, string reason)
    {
        return "T7UI " + Part(featureId, "?") + " place skipped: " + Part(place, "?") + " (" + LogText.OneLine(reason) + ")";
    }

    /// <summary>
    /// A fact for the in-game rounds, written once per session and only while General.DebugLog is
    /// on: "T7UI staff-cells debug: {fact}" (REQ-SET-05).
    /// </summary>
    public static string Fact(string fact)
    {
        return DebugLines.Fact(EngineId, fact);
    }

    /// <summary>How many table cells each restore route reached on the first switch-off.</summary>
    public static string RestoreRoutes(int columnCells, int rowCells)
    {
        return Fact(string.Format(
            CultureInfo.InvariantCulture,
            "the first switch-off reached {0} table cells through the columns and {1} through the rows",
            columnCells,
            rowCells));
    }

    private static string OnOff(bool on)
    {
        return on ? "on" : "off";
    }

    private static string Part(string? text, string empty)
    {
        string line = LogText.OneLine(text, PartLength);
        return line.Length == 0 ? empty : line;
    }
}
