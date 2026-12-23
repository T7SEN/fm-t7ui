// SPDX-License-Identifier: GPL-3.0-only
namespace T7UI.Core.TeamFixtures;

/// <summary>
/// What each team's row shows (REQ-FIX-02, REQ-FIX-03). A text that is missing or cannot be trusted
/// becomes a dash and the row stays. A team the game gives two slots, such as a club whose
/// reserve team is also its top youth team, shows once.
/// </summary>
public static class TileRules
{
    private const string Placeholder = "[%";

    /// <summary>
    /// The row for one team. <paramref name="steady"/> is true when the step before read the same
    /// match (<see cref="SameMatch"/>); the venue waits for that, because its texts do not all
    /// change in the same step. <paramref name="hasMatch"/> comes from <see cref="MatchWatch"/>. When it
    /// is false the other texts are the last match's, so none of them shows: the row says there
    /// is no match, or shows dashes while the game still gives a location. Without a full name
    /// there is then no row. <paramref name="hasSign"/> is true while <see cref="TilePart.MatchSign"/>
    /// has a text. The days wait for it: once a match is over and none follows, the game's days
    /// text counts from 1 January.
    /// </summary>
    public static RowPlan Plan(TileRead? read, bool steady, bool? hasMatch, bool hasSign)
    {
        if (read is null || (!HasText(read.Label) && !HasText(read.Team)))
        {
            return default;
        }

        bool label = HasText(read.Label);
        if (hasMatch == false)
        {
            // Without a match the full name is bound again too. Empty, the team is not the
            // manager's any more, and its short name on screen is an old one.
            if (!HasText(read.Team))
            {
                return default;
            }

            return HasText(read.Location)
                ? new RowPlan(RowKind.Match, label, false, false, false, false, false)
                : new RowPlan(RowKind.NoMatch, label, false, false, false, false, HasText(read.NoMatch));
        }

        bool venue = steady
            && HasText(read.Venue)
            && VenueRule.Holds(read.Location, read.Team, read.HomeTeam, read.OpponentLocation);
        return new RowPlan(RowKind.Match, label, HasText(read.Opponent), venue, HasText(read.Date), hasSign && HasText(read.Days), false);
    }

    /// <summary>
    /// True when both reads show the same match: every text that names it is equal. The days text
    /// is left out, because it changes every day.
    /// </summary>
    public static bool SameMatch(TileRead? a, TileRead? b)
    {
        return a is not null
            && b is not null
            && Same(a.Team, b.Team)
            && Same(a.Opponent, b.Opponent)
            && Same(a.Date, b.Date)
            && Same(a.Venue, b.Venue)
            && Same(a.Location, b.Location)
            && Same(a.HomeTeam, b.HomeTeam)
            && Same(a.OpponentLocation, b.OpponentLocation);
    }

    /// <summary>
    /// Fills <paramref name="kept"/> with one answer per slot: a slot with a row is kept unless a
    /// kept slot before it holds the same team. The full names decide; without them, two matches
    /// with the same five texts count as one team. It allocates nothing.
    /// </summary>
    public static void Distinct(IReadOnlyList<TileRead?> reads, IReadOnlyList<RowPlan> plans, bool[] kept)
    {
        ArgumentNullException.ThrowIfNull(reads);
        ArgumentNullException.ThrowIfNull(plans);
        ArgumentNullException.ThrowIfNull(kept);
        if (plans.Count != reads.Count || kept.Length != reads.Count)
        {
            throw new ArgumentException("There must be one plan and one place in kept for each read.", nameof(kept));
        }

        for (int i = 0; i < reads.Count; i++)
        {
            kept[i] = plans[i].Kind != RowKind.None && !KeptBefore(reads, plans, kept, i);
        }
    }

    /// <summary>
    /// Fills <paramref name="parts"/> with the texts that should be there and are empty, so they
    /// can be bound again. Only a team with a match has any. The date counts only when
    /// <paramref name="dateReady"/> says it has a binding.
    /// </summary>
    public static void EmptyParts(TileRead? read, bool? hasMatch, bool dateReady, List<TilePart> parts)
    {
        ArgumentNullException.ThrowIfNull(parts);
        parts.Clear();
        if (read is null || hasMatch != true)
        {
            return;
        }

        AddIfEmpty(parts, TilePart.Label, read.Label);
        AddIfEmpty(parts, TilePart.Opponent, read.Opponent);
        AddIfEmpty(parts, TilePart.Venue, read.Venue);
        AddIfEmpty(parts, TilePart.Days, read.Days);
        if (dateReady)
        {
            AddIfEmpty(parts, TilePart.Date, read.Date);
        }

        AddIfEmpty(parts, TilePart.Team, read.Team);
        AddIfEmpty(parts, TilePart.Location, read.Location);
        AddIfEmpty(parts, TilePart.HomeTeam, read.HomeTeam);
        AddIfEmpty(parts, TilePart.OpponentLocation, read.OpponentLocation);
    }

    private static void AddIfEmpty(List<TilePart> parts, TilePart part, string? text)
    {
        if (!HasText(text))
        {
            parts.Add(part);
        }
    }

    private static bool KeptBefore(IReadOnlyList<TileRead?> reads, IReadOnlyList<RowPlan> plans, bool[] kept, int slot)
    {
        for (int i = 0; i < slot; i++)
        {
            if (kept[i] && SameTeam(reads[i], plans[i], reads[slot], plans[slot]))
            {
                return true;
            }
        }

        return false;
    }

    private static bool SameTeam(TileRead? a, RowPlan planA, TileRead? b, RowPlan planB)
    {
        if (a is null || b is null)
        {
            return false;
        }

        if (HasText(a.Team) && HasText(b.Team))
        {
            return Same(a.Team, b.Team);
        }

        return planA.Kind == RowKind.Match
            && planB.Kind == RowKind.Match
            && Same(a.Label, b.Label)
            && Same(a.Opponent, b.Opponent)
            && Same(a.Venue, b.Venue)
            && Same(a.Days, b.Days)
            && Same(a.Date, b.Date);
    }

    private static bool Same(string? a, string? b)
    {
        return string.Equals(a, b, StringComparison.Ordinal);
    }

    // A text still holding one of the game's own [%...] placeholders never got its value.
    private static bool HasText(string? text)
    {
        return !string.IsNullOrWhiteSpace(text) && !text.Contains(Placeholder, StringComparison.Ordinal);
    }
}
