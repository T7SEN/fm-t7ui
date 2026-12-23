// SPDX-License-Identifier: GPL-3.0-only
using System.Globalization;
using System.Text;

namespace T7UI.Core.TeamFixtures;

/// <summary>
/// The team fixtures' log lines (REQ-FIX-05). None of them comes per row or per step: each one
/// marks a change, or something missing for a while.
/// </summary>
public static class TeamFixtureLines
{
    /// <summary>The feature id every line starts with after "T7UI ".</summary>
    public const string FeatureId = "team-fixtures";

    /// <summary>The start of every line.</summary>
    public const string Prefix = "T7UI " + FeatureId;

    /// <summary>What <see cref="NoFullRow"/> says when a row is complete, but its texts or the bar have no size to place it by.</summary>
    public const string NotMeasured = "the row or the top bar could not be measured";

    /// <summary>What <see cref="NoFullRow"/> says when only a row the bar has no room for is complete.</summary>
    public const string OutOfRoom = "the only full row has no room in the top bar";

    // In the order of TilePart.
    private static readonly string[] PartNames =
    {
        "team name", "opponent", "venue", "days", "date", "full name", "location", "home team", "opponent location", "match sign",
    };

    /// <summary>The line written when the number of rows the box shows changes.</summary>
    public static string Shown(int count)
    {
        return Prefix + " shown " + LogText.Count(count, "row");
    }

    /// <summary>
    /// The line written once, when the first complete row shows and the feature counts as working.
    /// </summary>
    public static string FirstShown()
    {
        return Prefix + " first row shown";
    }

    /// <summary>
    /// The line written once when the date cannot be set up, so every row has a dash there. It
    /// cuts the reason to one line.
    /// </summary>
    public static string DateRouteFailed(string? reason)
    {
        string part = LogText.OneLine(reason);
        return Prefix + " date not formatted: " + (part.Length == 0 ? "unknown" : part);
    }

    /// <summary>
    /// The line written once when the game's date box has not been on screen for a while. The
    /// rows' dates are made from it, so each is a dash until it is there.
    /// </summary>
    public static string DateBoxWaiting()
    {
        return Prefix + " date box not found yet, the dates wait for it";
    }

    /// <summary>
    /// The line written once per team slot and session when nothing about the team was read, so it
    /// has no row. The line cannot tell a club without that team from a path a game update
    /// renamed.
    /// </summary>
    public static string NothingRead(TeamSlot slot)
    {
        return Prefix + " " + TeamFixturePaths.Name(slot) + " not read: no club, no such team, or a game update changed its data";
    }

    /// <summary>
    /// The line written when empty texts are bound again and one of them is new to the team's row
    /// in this box. It names every text that is empty then.
    /// </summary>
    public static string BoundAgain(TeamSlot slot, IReadOnlyList<TilePart> parts)
    {
        ArgumentNullException.ThrowIfNull(parts);
        StringBuilder line = new(Prefix + " " + TeamFixturePaths.Name(slot) + " ");
        for (int i = 0; i < parts.Count; i++)
        {
            _ = line.Append(i == 0 ? string.Empty : ", ").Append(PartNames[(int)parts[i]]);
        }

        return line.Append(" empty, bound again").ToString();
    }

    /// <summary>The line written when the top bar has no room for even one row.</summary>
    public static string NoRoom()
    {
        return Prefix + " no room for a row in the top bar";
    }

    /// <summary>
    /// The line written when no row has had all its texts for <see cref="RowWatch.Limit"/> steps.
    /// <paramref name="gaps"/> comes from <see cref="Gaps"/>.
    /// </summary>
    public static string NoFullRow(string gaps)
    {
        return Prefix + " no full row for " + LogText.Count(RowWatch.Limit, "second") + ": " + gaps;
    }

    /// <summary>
    /// The dashes of each team's row, such as "top-youth opponent, venue; next-youth date".
    /// <paramref name="plans"/> holds one plan per slot, in bar order.
    /// </summary>
    public static string Gaps(IReadOnlyList<RowPlan> plans)
    {
        ArgumentNullException.ThrowIfNull(plans);
        StringBuilder gaps = new();
        for (int i = 0; i < plans.Count; i++)
        {
            RowPlan plan = plans[i];
            if (plan.Kind is not (RowKind.Match or RowKind.NoMatch) || plan.IsComplete)
            {
                continue;
            }

            _ = gaps.Append(gaps.Length == 0 ? string.Empty : "; ").Append(TeamFixturePaths.Name(TeamFixturePaths.Slots[i]));
            AddDashes(gaps, plan);
        }

        return gaps.Length == 0 ? "no team read" : gaps.ToString();
    }

    /// <summary>
    /// The line written once when the game's text for a team with no match cannot be made, so
    /// such a row has a dash. It cuts the reason to one line.
    /// </summary>
    public static string NoMatchTextFailed(string? reason)
    {
        string part = LogText.OneLine(reason);
        return Prefix + " text for no match not made: " + (part.Length == 0 ? "unknown" : part);
    }

    /// <summary>
    /// For the debug log: every text read for a team, whether it has a match, and what its row
    /// makes of them.
    /// </summary>
    public static string Texts(TeamSlot slot, TileRead read, string? matchSign, bool? hasMatch, RowPlan plan)
    {
        ArgumentNullException.ThrowIfNull(read);
        string answer = hasMatch switch { true => "yes", false => "no", _ => "unknown" };
        string text = TeamFixturePaths.Name(slot)
            + " label " + Quote(read.Label)
            + ", opponent " + Quote(read.Opponent)
            + ", venue " + Quote(read.Venue)
            + ", days " + Quote(read.Days)
            + ", date " + Quote(read.Date)
            + ", name " + Quote(read.Team)
            + ", location " + Quote(read.Location)
            + ", home team " + Quote(read.HomeTeam)
            + ", opponent location " + Quote(read.OpponentLocation)
            + ", no match " + Quote(read.NoMatch)
            + ", sign " + Quote(matchSign)
            + ", has match " + answer
            + ", row " + plan.Kind;
        StringBuilder dashes = new();
        AddDashes(dashes, plan);
        return dashes.Length == 0 ? text : text + ", dashes" + dashes;
    }

    /// <summary>
    /// For the debug log: the measured width of each place of a team's row and the tallest of
    /// them, in whole pixels; "none" for one that has no size yet.
    /// </summary>
    public static string Sizes(TeamSlot slot, IReadOnlyList<double> widths, double height)
    {
        ArgumentNullException.ThrowIfNull(widths);
        StringBuilder line = new(TeamFixturePaths.Name(slot) + " widths ");
        for (int i = 0; i < widths.Count; i++)
        {
            _ = line.Append(i == 0 ? string.Empty : ", ").Append(Whole(widths[i]));
        }

        return line.Append("; height ").Append(Whole(height)).ToString();
    }

    private static string Whole(double size)
    {
        return size > 0 && size < int.MaxValue
            ? ((int)Math.Round(size)).ToString(CultureInfo.InvariantCulture)
            : "none";
    }

    // The text without the game's markup, so a whole team fits in one line.
    private static string Quote(string? text)
    {
        if (text is null)
        {
            return "none";
        }

        StringBuilder plain = new("\"");
        bool inTag = false;
        for (int i = 0; i < text.Length; i++)
        {
            char c = text[i];
            if (c == '<')
            {
                inTag = true;
            }
            else if (c == '>' && inTag)
            {
                inTag = false;
            }
            else if (!inTag)
            {
                _ = plain.Append(c);
            }
        }

        return plain.Append('"').ToString();
    }

    private static void AddDashes(StringBuilder gaps, RowPlan plan)
    {
        if (plan.Kind is not (RowKind.Match or RowKind.NoMatch))
        {
            return;
        }

        bool first = true;
        Add(gaps, plan.Label, PartNames[(int)TilePart.Label], ref first);
        if (plan.Kind == RowKind.NoMatch)
        {
            Add(gaps, plan.NoMatch, "text for no match", ref first);
            return;
        }

        Add(gaps, plan.Opponent, PartNames[(int)TilePart.Opponent], ref first);
        Add(gaps, plan.Venue, PartNames[(int)TilePart.Venue], ref first);
        Add(gaps, plan.Date, PartNames[(int)TilePart.Date], ref first);
        Add(gaps, plan.Days, PartNames[(int)TilePart.Days], ref first);
    }

    private static void Add(StringBuilder gaps, bool shown, string name, ref bool first)
    {
        if (shown)
        {
            return;
        }

        _ = gaps.Append(first ? " " : ", ").Append(name);
        first = false;
    }
}
