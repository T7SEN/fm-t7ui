// SPDX-License-Identifier: GPL-3.0-only
namespace T7UI.Core.TeamFixtures;

/// <summary>
/// The room the team tiles may take in the game's top bar (REQ-FIX-04). The bar's right part
/// pushes its contents to the right, so the free space it holds is the stretch between its start
/// and the start of the group the tiles and the badge sit in; the row's own width counts as room
/// too. The gap the row keeps from the badge and a little slack come off. When the right part
/// holds all the bar's free space the answer does not change as tiles show or drop. When the
/// menu's side shares it (the 27.2.0 template gives both sides the same grow), only the right
/// part's share counts at first and the room grows as the row does, so tiles may show over a few
/// steps; either way they never take more than the free space less the gap and the slack.
/// </summary>
public static class TileRoom
{
    /// <summary>The space between two tiles and between the row and the badge.</summary>
    public const double Gap = 8;

    /// <summary>The space always left free at the menu's side.</summary>
    public const double Slack = 16;

    /// <summary>
    /// The room for the tiles, from the last layout: where the bar's right part starts, where the
    /// group with the tiles starts, and the row's width with its right margin. A position left of
    /// the screen is still a measure. NaN when a measure is NaN or infinite, or the width is below
    /// 0 (before the first layout), so no tile fits.
    /// </summary>
    public static double For(double barStart, double containerStart, double rowWidth)
    {
        if (!double.IsFinite(barStart) || !double.IsFinite(containerStart) || !double.IsFinite(rowWidth) || rowWidth < 0)
        {
            return double.NaN;
        }

        return containerStart + rowWidth - barStart - Gap - Slack;
    }
}
