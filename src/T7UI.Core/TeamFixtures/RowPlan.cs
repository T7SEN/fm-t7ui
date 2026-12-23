// SPDX-License-Identifier: GPL-3.0-only
using System.Runtime.InteropServices;

namespace T7UI.Core.TeamFixtures;

/// <summary>
/// What each place of a row shows (REQ-FIX-03): the game's text where the answer is true, a dash
/// where it is false.
/// </summary>
[StructLayout(LayoutKind.Auto)]
public readonly record struct RowPlan(RowKind Kind, bool Label, bool Opponent, bool Venue, bool Date, bool Days, bool NoMatch)
{
    /// <summary>The row shown when no team could be read.</summary>
    public static RowPlan DashRow => new(RowKind.Empty, false, false, false, false, false, false);

    /// <summary>True when the row shows no dash.</summary>
    public bool IsComplete => Kind switch
    {
        RowKind.Match => Label && Opponent && Venue && Date && Days,
        RowKind.NoMatch => Label && NoMatch,
        _ => false,
    };
}
