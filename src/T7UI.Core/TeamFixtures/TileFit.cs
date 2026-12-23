// SPDX-License-Identifier: GPL-3.0-only
namespace T7UI.Core.TeamFixtures;

/// <summary>
/// Which rows of the team fixtures box show, from how many fit (<see cref="BlockFit"/>) and what
/// showed last step (REQ-FIX-03, REQ-FIX-04).
/// </summary>
public static class TileFit
{
    /// <summary>
    /// Fills <paramref name="show"/> with one answer per slot, in bar order. When the widths and
    /// the room were <paramref name="measured"/>, the first <paramref name="fit"/> rows
    /// that <see cref="TileRules.Distinct"/> kept show. When they were not, no new row shows:
    /// a row shows only while it is kept and <paramref name="shownNow"/>, so a shown row whose
    /// team is gone or turns out to be another row's team still goes. It allocates nothing.
    /// </summary>
    public static void Show(bool measured, int fit, IReadOnlyList<bool> kept, IReadOnlyList<bool> shownNow, bool[] show)
    {
        ArgumentNullException.ThrowIfNull(kept);
        ArgumentNullException.ThrowIfNull(shownNow);
        ArgumentNullException.ThrowIfNull(show);
        if (kept.Count != show.Length || shownNow.Count != show.Length)
        {
            throw new ArgumentException("kept, shownNow and show need one entry per slot");
        }

        int counted = 0;
        for (int i = 0; i < show.Length; i++)
        {
            if (!kept[i])
            {
                show[i] = false;
                continue;
            }

            show[i] = measured ? counted < fit : shownNow[i];
            counted++;
        }
    }

    /// <summary>
    /// True when a shown row would go in this step while a kept row that takes its place is not
    /// <paramref name="ready"/>. The box then stays as it is for the step, so it never blinks.
    /// </summary>
    public static bool Waits(bool ready, IReadOnlyList<bool> kept, IReadOnlyList<bool> shownNow, IReadOnlyList<bool> show)
    {
        ArgumentNullException.ThrowIfNull(kept);
        ArgumentNullException.ThrowIfNull(shownNow);
        ArgumentNullException.ThrowIfNull(show);
        bool goes = false;
        bool comes = false;
        for (int i = 0; i < show.Count; i++)
        {
            goes |= shownNow[i] && !show[i];
            comes |= kept[i] && !shownNow[i];
        }

        return !ready && goes && comes;
    }
}
