// SPDX-License-Identifier: GPL-3.0-only
namespace T7UI.Core.TeamFixtures;

/// <summary>
/// The room the team fixtures box may take in the game's top bar (REQ-FIX-04). The bar's right
/// part holds one group, the one the box and the badge sit in, so the free space it holds is its
/// own width less the group's. That is the same in a language read from right to left, where the
/// game mirrors the bar and the free space is on the group's other side. The menu's side may hold free
/// space too: the layout shares the bar's free space by each part's grow, and the 27.2.1 bar
/// gives both sides the same grow, so the right part holds only half of it. Its free space
/// divided by its share is the bar's whole free space. The box's own width counts as room as
/// well, and the gap the box keeps from the badge and a little slack come off. The answer then
/// stays the same as rows show or drop, so the rows that fit show in one step.
/// </summary>
public static class TileRoom
{
    /// <summary>The space between the box and the badge.</summary>
    public const double Gap = 8;

    /// <summary>The space always left free at the menu's side.</summary>
    public const double Slack = 16;

    /// <summary>
    /// The right part's share of the bar's free space: its grow over the grow of every part of
    /// the bar that takes room, the right part included. NaN when the right part does not grow,
    /// or a value is not a real number, or the whole is smaller than the part, so no row fits.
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
    /// The room for the box, from the last layout: the width of the bar's right part, the width of
    /// the group with the box, the box's width with its gap, and the right part's share of the
    /// bar's free space (<see cref="Share"/>). A group wider than the right part is still a
    /// measure. NaN when a width is NaN, infinite or below 0 (before the first layout), or the
    /// share is not above 0 and at most 1, so no row fits.
    /// </summary>
    public static double For(double partWidth, double groupWidth, double boxWidth, double share)
    {
        if (!double.IsFinite(partWidth)
            || partWidth < 0
            || !double.IsFinite(groupWidth)
            || groupWidth < 0
            || !double.IsFinite(boxWidth)
            || boxWidth < 0
            || !double.IsFinite(share)
            || share <= 0
            || share > 1)
        {
            return double.NaN;
        }

        return (partWidth - groupWidth) / share + boxWidth - Gap - Slack;
    }
}
