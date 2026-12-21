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
}
