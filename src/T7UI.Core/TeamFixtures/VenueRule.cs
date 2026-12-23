// SPDX-License-Identifier: GPL-3.0-only
namespace T7UI.Core.TeamFixtures;

/// <summary>
/// Whether the venue the game gives can be shown (REQ-FIX-02). The game's number for a team's next
/// location can stay on the last match for a while, so it counts only when the listed home team
/// and the opponent's own number fit it. Checked against the logged matches of 27.2.1.
/// </summary>
public static class VenueRule
{
    private const string Home = "1";
    private const string Away = "2";
    private const string Neutral = "3";

    /// <summary>
    /// True when the values agree. A home match needs the team itself listed first, an away match
    /// needs another team listed first, and a neutral one needs the opponent on neutral too. For
    /// home and away the opponent may give either side, because it can have another match before
    /// this one. A missing or unknown value never agrees. Two mixes cannot be told apart, both
    /// while the number is still on an earlier match: a neutral one, for an opponent whose own next
    /// match is neutral, and a home or away one that fits the listed home team of a neutral match.
    /// </summary>
    public static bool Holds(string? location, string? team, string? homeTeam, string? opponentLocation)
    {
        if (string.IsNullOrWhiteSpace(team) || string.IsNullOrWhiteSpace(homeTeam))
        {
            return false;
        }

        bool listedFirst = string.Equals(team, homeTeam, StringComparison.Ordinal);
        return location switch
        {
            Home => listedFirst && opponentLocation is Home or Away,
            Away => !listedFirst && opponentLocation is Home or Away,
            Neutral => opponentLocation is Neutral,
            _ => false,
        };
    }
}
