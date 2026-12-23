// SPDX-License-Identifier: GPL-3.0-only
namespace T7UI.Core.TeamFixtures;

/// <summary>
/// How the team fixtures box fits the room the top bar has left (REQ-FIX-04). Each column is as
/// wide as its widest row. A tight bar first moves the rows a little closer, then drops the
/// date, then the days, and only then a row, so the box never pushes the menu, the badge or the
/// date box and never grows taller than the bar.
/// </summary>
public static class BlockFit
{
    /// <summary>The columns of a row, in order: team, opponent with venue, date, days.</summary>
    public const int Columns = 4;

    /// <summary>The date's column.</summary>
    public const int DateColumn = 2;

    /// <summary>The days text's column.</summary>
    public const int DaysColumn = 3;

    // The part of a text's height that is empty space above and below its letters. The game rounds
    // that height to 17 or 18 by where the text lies, and three rows of 18 need a quarter of it.
    private const double OverlapShare = 0.28;

    /// <summary>
    /// As many rows, counted from the first, as the height allows and some form has the width
    /// for, in the widest form that fits them. No room, no row height or a first
    /// row without real widths gives a plan of 0 rows. A gap or padding below 0, or NaN, counts as
    /// none. It allocates nothing.
    /// </summary>
    public static BlockPlan Plan(double roomWidth, double roomHeight, IReadOnlyList<BlockRow> rows, double rowHeight, double columnGap, double padX, double padY)
    {
        ArgumentNullException.ThrowIfNull(rows);
        if (!(roomWidth > 0) || !(roomHeight > 0) || !IsReal(rowHeight))
        {
            return default;
        }

        double gap = OrNone(columnGap);
        double padWidth = OrNone(padX);
        double padHeight = OrNone(padY);
        for (int count = RowsByHeight(roomHeight, rows, rowHeight, padHeight); count > 0; count--)
        {
            for (BlockForm form = BlockForm.Full; form <= BlockForm.TeamAndOpponent; form++)
            {
                if (Width(rows, count, form, gap, out double minimum) + padWidth <= roomWidth)
                {
                    return new BlockPlan(form, count, Overlap(count, roomHeight, rowHeight, padHeight), minimum);
                }
            }
        }

        return default;
    }

    /// <summary>
    /// The plan for a step that cannot measure the rows: the <paramref name="last"/> one, or its
    /// narrowest form when a shown row changed between a match and no match since then, because
    /// the last widths say nothing about it. <paramref name="noMatchThen"/> and
    /// <paramref name="noMatchNow"/> say per slot which rows have no match.
    /// </summary>
    public static BlockPlan UntilMeasured(BlockPlan last, IReadOnlyList<bool> noMatchThen, IReadOnlyList<bool> noMatchNow, IReadOnlyList<bool> show)
    {
        ArgumentNullException.ThrowIfNull(noMatchThen);
        ArgumentNullException.ThrowIfNull(noMatchNow);
        ArgumentNullException.ThrowIfNull(show);
        for (int i = 0; i < show.Count; i++)
        {
            if (show[i] && noMatchThen[i] != noMatchNow[i])
            {
                return last with { Form = BlockForm.TeamAndOpponent, OpponentMinimum = 0 };
            }
        }

        return last;
    }

    /// <summary>True when the form shows the column.</summary>
    public static bool HasColumn(BlockForm form, int column)
    {
        return column switch
        {
            DateColumn => form == BlockForm.Full,
            DaysColumn => form != BlockForm.TeamAndOpponent,
            _ => true,
        };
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

    private static int RowsByHeight(double roomHeight, IReadOnlyList<BlockRow> rows, double rowHeight, double padHeight)
    {
        int count = 0;
        while (count < rows.Count && HasWidths(rows[count]))
        {
            count++;
        }

        while (count > 0)
        {
            bool fits = count == 1
                ? padHeight + rowHeight <= roomHeight
                : Overlap(count, roomHeight, rowHeight, padHeight) <= rowHeight * OverlapShare;
            if (fits)
            {
                break;
            }

            count--;
        }

        return count;
    }

    private static double Overlap(int count, double roomHeight, double rowHeight, double padHeight)
    {
        double over = padHeight + (count * rowHeight) - roomHeight;
        return count > 1 && over > 0 ? over / (count - 1) : 0;
    }

    private static double Width(IReadOnlyList<BlockRow> rows, int count, BlockForm form, double gap, out double minimum)
    {
        double team = 0;
        double opponent = 0;
        double date = 0;
        double days = 0;
        double noMatch = 0;
        bool anyMatch = false;
        for (int i = 0; i < count; i++)
        {
            BlockRow row = rows[i];
            team = Math.Max(team, row.Team);
            if (row.NoMatch)
            {
                noMatch = Math.Max(noMatch, row.Opponent);
                continue;
            }

            anyMatch = true;
            opponent = Math.Max(opponent, row.Opponent);
            date = Math.Max(date, row.Date);
            days = Math.Max(days, row.Days);
        }

        // With no match in any row, the date and days columns are not there at all.
        double tail = 0;
        if (anyMatch)
        {
            tail += HasColumn(form, DateColumn) ? gap + date : 0;
            tail += HasColumn(form, DaysColumn) ? gap + days : 0;
        }

        minimum = Math.Max(0, noMatch - tail);
        return team + gap + Math.Max(opponent, minimum) + tail;
    }

    private static bool HasWidths(BlockRow row)
    {
        return IsReal(row.Team)
            && IsReal(row.Opponent)
            && (row.NoMatch || (IsReal(row.Date) && IsReal(row.Days)));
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
