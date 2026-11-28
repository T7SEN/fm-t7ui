// SPDX-License-Identifier: GPL-3.0-only
using System.Globalization;

using T7UI.Core.Settings;

namespace T7UI.Core.Squad;

/// <summary>
/// The Info lines of a live per-screen switch in the squad features (REQ-SET-04): one per
/// feature and screen that changed, with counts, never one per row. For example
/// "T7UI jadedness screen TacticsTable switched off live: 18 cells restored" and
/// "T7UI squad-condition screen SquadTable switched on live: 4 full headers".
/// Numbers are written the same in every culture.
/// </summary>
public static class SquadScreenLines
{
    /// <summary>The cells of the screen's tables went back to the game's look.</summary>
    public static string CellsOff(string featureId, Screen screen, int restored, int failed)
    {
        return Line(featureId, screen, "switched off live: {0} cells restored", restored, failed);
    }

    /// <summary>The cells of the screen's tables show T7UI's texts again.</summary>
    public static string CellsOn(string featureId, Screen screen, int cells, int failed)
    {
        return Line(featureId, screen, "switched on live: {0} cells", cells, failed);
    }

    /// <summary>The full headers of the screen's tables went back to the game's text.</summary>
    public static string HeadersOff(string featureId, Screen screen, int restored, int failed)
    {
        return Line(featureId, screen, "switched off live: {0} full headers restored", restored, failed);
    }

    /// <summary>The full headers of the screen's tables show the full names again.</summary>
    public static string HeadersOn(string featureId, Screen screen, int headers, int failed)
    {
        return Line(featureId, screen, "switched on live: {0} full headers", headers, failed);
    }

    private static string Line(string featureId, Screen screen, string format, int count, int failed)
    {
        string line = "T7UI " + featureId + " screen " + ScreenCatalogue.Key(screen) + " "
            + string.Format(CultureInfo.InvariantCulture, format, count);
        return failed > 0
            ? line + string.Format(CultureInfo.InvariantCulture, "; {0} failed", failed)
            : line;
    }
}
