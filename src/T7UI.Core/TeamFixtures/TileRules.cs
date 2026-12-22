// SPDX-License-Identifier: GPL-3.0-only
namespace T7UI.Core.TeamFixtures;

/// <summary>
/// Which rows show (REQ-FIX-03): a row shows only when all five texts were read, and a team the
/// game gives two slots, such as a club whose reserve team is also its top youth team, shows once.
/// </summary>
public static class TileRules
{
    private const string Placeholder = "[%";

    /// <summary>
    /// True when the read has all five texts, none of them empty, only white space, or still
    /// holding one of the game's own <c>[%...]</c> placeholders (a date format such as
    /// <c>[%date#1-short_day_month]</c>), which means the value never came in.
    /// </summary>
    public static bool IsFull(TileRead? read)
    {
        return read is not null
            && HasText(read.Label)
            && HasText(read.Opponent)
            && HasText(read.Venue)
            && HasText(read.Days)
            && HasText(read.Date);
    }

    /// <summary>
    /// True when the team name, opponent, venue and days text came in but the date did not, by
    /// the same test <see cref="IsFull"/> uses. The opponent, venue and date all come from the
    /// team's next match, so a date missing on its own most likely means the game did not format
    /// it. What a team with no next match gives has not been seen in game.
    /// </summary>
    public static bool DateOnlyMissing(TileRead? read)
    {
        return read is not null
            && HasText(read.Label)
            && HasText(read.Opponent)
            && HasText(read.Venue)
            && HasText(read.Days)
            && !HasText(read.Date);
    }

    /// <summary>
    /// Fills <paramref name="shown"/> with one answer per read, in order: a read shows when it is
    /// full and no read before it that shows has the same five texts (compared exactly). It
    /// allocates nothing, so the step can call it every second.
    /// </summary>
    public static void Visible(IReadOnlyList<TileRead?> reads, bool[] shown)
    {
        ArgumentNullException.ThrowIfNull(reads);
        ArgumentNullException.ThrowIfNull(shown);
        if (shown.Length != reads.Count)
        {
            throw new ArgumentException("There must be one place in shown for each read.", nameof(shown));
        }

        for (int i = 0; i < reads.Count; i++)
        {
            TileRead? read = reads[i];
            shown[i] = read is not null && IsFull(read) && !ShownBefore(reads, shown, i, read);
        }
    }

    private static bool ShownBefore(IReadOnlyList<TileRead?> reads, bool[] shown, int end, TileRead read)
    {
        for (int i = 0; i < end; i++)
        {
            TileRead? earlier = reads[i];
            if (shown[i] && earlier is not null && SameTexts(earlier, read))
            {
                return true;
            }
        }

        return false;
    }

    private static bool SameTexts(TileRead a, TileRead b)
    {
        return string.Equals(a.Label, b.Label, StringComparison.Ordinal)
            && string.Equals(a.Opponent, b.Opponent, StringComparison.Ordinal)
            && string.Equals(a.Venue, b.Venue, StringComparison.Ordinal)
            && string.Equals(a.Days, b.Days, StringComparison.Ordinal)
            && string.Equals(a.Date, b.Date, StringComparison.Ordinal);
    }

    private static bool HasText(string? text)
    {
        return !string.IsNullOrWhiteSpace(text) && !text.Contains(Placeholder, StringComparison.Ordinal);
    }
}
