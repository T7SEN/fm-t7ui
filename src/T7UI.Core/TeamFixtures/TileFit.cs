// SPDX-License-Identifier: GPL-3.0-only
namespace T7UI.Core.TeamFixtures;

/// <summary>
/// How many tiles fit in the room the top bar has left (REQ-FIX-04). Tiles drop from the last, so
/// the bar never pushes the menu, the badge or the date box.
/// </summary>
public static class TileFit
{
    /// <summary>
    /// The number of tiles, counted from the first, that fit in <paramref name="room"/>. It adds
    /// the widths in order, with <paramref name="gap"/> between two tiles, and stops before the
    /// first tile that does not fit. <paramref name="widths"/> holds one measured width for each
    /// tile <see cref="TileRules.Visible"/> kept, in bar order, measured even while the tile is
    /// dropped. A width of 0, NaN, below 0 or infinite is not a real measure, so it stops the
    /// count too. No room (0 or less, or NaN) fits no tile. A gap below 0 or NaN counts as no gap.
    /// </summary>
    public static int Count(double room, IReadOnlyList<double> widths, double gap)
    {
        ArgumentNullException.ThrowIfNull(widths);
        if (!(room > 0))
        {
            return 0;
        }

        double space = gap > 0 ? gap : 0;
        double used = 0;
        for (int i = 0; i < widths.Count; i++)
        {
            double width = widths[i];
            if (!(width > 0) || double.IsInfinity(width))
            {
                return i;
            }

            double next = used + (i > 0 ? space : 0) + width;
            if (next > room)
            {
                return i;
            }

            used = next;
        }

        return widths.Count;
    }

    /// <summary>
    /// Fills <paramref name="show"/> with one answer per slot, in bar order. When the widths and
    /// the room were <paramref name="measured"/>, the first <paramref name="fit"/> tiles
    /// that <see cref="TileRules.Visible"/> kept show. When they were not, no new tile shows:
    /// a tile shows only while it is kept and <paramref name="shownNow"/>, so a shown tile
    /// whose texts stop being full or turn out to be the same team still goes. It allocates
    /// nothing.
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
}
