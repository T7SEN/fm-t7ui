// SPDX-License-Identifier: GPL-3.0-only
using System.Globalization;

namespace T7UI.Core.StaffTable;

/// <summary>
/// The staff cell engine's log lines: one when installed, one per feature and place the first
/// time it applies, and once per session the facts the in-game round confirms. Never one per
/// cell or row. Every part is cut to one line (coding patterns section 8).
/// </summary>
public static class StaffCellLines
{
    private const int PartLength = 80;

    /// <summary>The line written once the patches are in place.</summary>
    public static string Installed(bool dataTables, bool scoutCells)
    {
        return "T7UI staff-cells installed: prefix on SI.Bindable.SIText.BindToData; postfixes on the SIText value callback, "
            + "StreamedTable.CreateRowCell, OnAttachToPanel and OnDetachFromPanel; data-table cells "
            + OnOff(dataTables) + ", scout cells " + OnOff(scoutCells);
    }

    /// <summary>The first time a feature applies to a staff table.</summary>
    public static string AppliedTable(string featureId, string? tableName, string? listPath, string? factoryName, int staffColumns)
    {
        return string.Format(
            CultureInfo.InvariantCulture,
            "T7UI {0} applied: table {1} on {2} ({3}, {4} staff column{5})",
            Part(featureId, "?"),
            Part(tableName, "(unnamed)"),
            Part(listPath, "(no list)"),
            Part(factoryName, "unknown factory"),
            staffColumns,
            staffColumns == 1 ? string.Empty : "s");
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

    /// <summary>A fact for the in-game round, written once per session.</summary>
    public static string Fact(string fact)
    {
        return "T7UI staff-cells fact: " + LogText.OneLine(fact);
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
