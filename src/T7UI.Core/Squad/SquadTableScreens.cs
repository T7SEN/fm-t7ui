// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core.Settings;

namespace T7UI.Core.Squad;

/// <summary>
/// The per-screen switch of each squad table kind (REQ-SET-04): a Squad table is the SquadTable
/// screen and a Tactics table (the Tactics screen and the pre-match team selection) is the
/// TacticsTable screen. Both screens gate squad-condition, full headers included, and jadedness.
/// Asked once when a table is classified and again on a live switch, never per row.
/// </summary>
public static class SquadTableScreens
{
    private static readonly SquadTableKind[] Kinds = { SquadTableKind.Squad, SquadTableKind.Tactics };

    /// <summary>The table kinds that have a screen, in screen key order.</summary>
    public static IReadOnlyList<SquadTableKind> TableKinds => Kinds;

    /// <summary>The screen of a table kind; false, and SquadTable as a placeholder, for None or any other value.</summary>
    public static bool TryScreenOf(SquadTableKind kind, out Screen screen)
    {
        switch (kind)
        {
            case SquadTableKind.Squad:
                screen = Screen.SquadTable;
                return true;
            case SquadTableKind.Tactics:
                screen = Screen.TacticsTable;
                return true;
            default:
                screen = Screen.SquadTable;
                return false;
        }
    }

    /// <summary>True when the kind has a screen and it is on in the snapshot; false for None, which T7UI never changes.</summary>
    public static bool IsOn(SquadTableKind kind, ScreenSwitches screens)
    {
        return TryScreenOf(kind, out Screen screen) && screens.IsOn(screen);
    }

    /// <summary>True when the kind has a screen and it differs between the two snapshots.</summary>
    public static bool Changed(SquadTableKind kind, ScreenSwitches now, ScreenSwitches before)
    {
        return TryScreenOf(kind, out Screen screen) && now.Changed(screen, before);
    }
}
