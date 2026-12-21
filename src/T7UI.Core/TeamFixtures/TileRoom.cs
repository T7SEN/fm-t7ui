// SPDX-License-Identifier: GPL-3.0-only
namespace T7UI.Core.TeamFixtures;

/// <summary>
/// The room the team tiles may take in the game's top bar (REQ-FIX-04). The bar's right part
/// pushes its contents to the right, so the free space it holds is the stretch between its start
/// and the start of the group the tiles and the badge sit in. The menu's side may hold free space
/// too: the layout shares the bar's free space by each part's grow, and the 27.2.1 bar gives both
/// sides the same grow, so the right part holds only half of it. Its free space divided by its
/// share is the bar's whole free space. The row's own width counts as room as well, and the gap
/// the row keeps from the badge and a little slack come off. The answer then stays the same as
/// tiles show or drop, so the tiles that fit show in one step.
/// </summary>
public static class TileRoom
{
    /// <summary>The space between two tiles and between the row and the badge.</summary>
    public const double Gap = 8;

    /// <summary>The space always left free at the menu's side.</summary>
    public const double Slack = 16;

    /// <summary>
    /// The right part's share of the bar's free space: its grow over the grow of every part of
    /// the bar that takes room, the right part included. NaN when the right part does not grow,
    /// or a value is not a real number, or the whole is smaller than the part, so no tile fits.
    /// </summary>
    public static double Share(double partGrow, double totalGrow)
    {
        if (!double.IsFinite(partGrow) || !double.IsFinite(totalGrow) || partGrow <= 0 || totalGrow < partGrow)
        {
            return double.NaN;
        }

        return partGrow / totalGrow;
    }

    /// <summary>
    /// The room for the tiles, from the last layout: where the bar's right part starts, where the
    /// group with the tiles starts, the row's width with its right margin, and the right part's
    /// share of the bar's free space (<see cref="Share"/>). A position left of the screen is still
    /// a measure. NaN when a measure is NaN or infinite, the width is below 0 (before the first
    /// layout), or the share is not above 0 and at most 1, so no tile fits.
    /// </summary>
    public static double For(double barStart, double containerStart, double rowWidth, double share)
    {
        if (!double.IsFinite(barStart)
            || !double.IsFinite(containerStart)
            || !double.IsFinite(rowWidth)
            || rowWidth < 0
            || !double.IsFinite(share)
            || share <= 0
            || share > 1)
        {
            return double.NaN;
        }

        return (containerStart - barStart) / share + rowWidth - Gap - Slack;
    }
}
