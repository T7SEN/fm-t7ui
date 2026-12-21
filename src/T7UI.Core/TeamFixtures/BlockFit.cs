// SPDX-License-Identifier: GPL-3.0-only
namespace T7UI.Core.TeamFixtures;

/// <summary>
/// How many rows of the team fixtures box fit in the room the top bar has left (REQ-FIX-04). The
/// box has one row per team and four columns, each as wide as its widest row, so a row can widen
/// the whole box. Rows drop from the last, by width or by height, so the box never pushes the
/// menu, the badge or the date box and never grows taller than the bar.
/// </summary>
public static class BlockFit
{
    /// <summary>The columns of a row, in order: team, opponent with venue, date, days.</summary>
    public const int Columns = 4;

    /// <summary>
    /// The number of rows, counted from the first, that fit in a room of
    /// <paramref name="roomWidth"/> by <paramref name="roomHeight"/>. <paramref name="widths"/>
    /// holds <see cref="Columns"/> widths per row, for each row <see cref="TileRules.Visible"/>
    /// kept, in bar order. For k rows the box's width is <paramref name="padX"/>, plus the widest
    /// of the first k rows in each column, plus <paramref name="columnGap"/> between neighbouring
    /// columns; its height is <paramref name="padY"/> plus k times <paramref name="rowHeight"/>.
    /// It stops before the first row that breaks either limit or has a width that is not a real
    /// number above 0. A room or row height not above 0, or NaN, fits no row; an infinite room
    /// fits every row the other limit allows. A gap or padding below 0, or NaN, counts as none;
    /// an infinite one fits no row. It allocates nothing.
    /// </summary>
    public static int Count(double roomWidth, double roomHeight, IReadOnlyList<double> widths, double rowHeight, double columnGap, double padX, double padY)
    {
        ArgumentNullException.ThrowIfNull(widths);
        if (widths.Count % Columns != 0)
        {
            throw new ArgumentException("widths needs " + Columns + " widths per row", nameof(widths));
        }

        if (!(roomWidth > 0) || !(roomHeight > 0) || !(rowHeight > 0))
        {
            return 0;
        }

        double fixedWidth = OrNone(padX) + (OrNone(columnGap) * (Columns - 1));
        double fixedHeight = OrNone(padY);
        double team = 0;
        double opponent = 0;
        double date = 0;
        double days = 0;
        int rows = widths.Count / Columns;
        for (int row = 0; row < rows; row++)
        {
            int start = row * Columns;
            if (!IsReal(widths[start]) || !IsReal(widths[start + 1]) || !IsReal(widths[start + 2]) || !IsReal(widths[start + 3]))
            {
                return row;
            }

            team = Math.Max(team, widths[start]);
            opponent = Math.Max(opponent, widths[start + 1]);
            date = Math.Max(date, widths[start + 2]);
            days = Math.Max(days, widths[start + 3]);
            double width = fixedWidth + team + opponent + date + days;
            double height = fixedHeight + ((row + 1) * rowHeight);
            if (width > roomWidth || height > roomHeight)
            {
                return row;
            }
        }

        return rows;
    }

    /// <summary>
    /// The height every row takes, so the four columns line up: the tallest of
    /// <paramref name="heights"/> that is a real number above 0, or NaN when none is.
    /// </summary>
    public static double RowHeight(IReadOnlyList<double> heights)
    {
        ArgumentNullException.ThrowIfNull(heights);
        double tallest = double.NaN;
        for (int i = 0; i < heights.Count; i++)
        {
            double height = heights[i];
            if (IsReal(height) && !(height <= tallest))
            {
                tallest = height;
            }
        }

        return tallest;
    }

    private static bool IsReal(double value)
    {
        return value > 0 && !double.IsInfinity(value);
    }

    private static double OrNone(double value)
    {
        return value > 0 ? value : 0;
    }
}
