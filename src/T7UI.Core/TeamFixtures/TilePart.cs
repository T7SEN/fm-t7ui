// SPDX-License-Identifier: GPL-3.0-only
namespace T7UI.Core.TeamFixtures;

/// <summary>
/// The texts T7UI reads for one team (REQ-FIX-02). The row shows the first five; the rest say
/// whether those can be trusted.
/// </summary>
public enum TilePart
{
    /// <summary>The team's short name, as the game words it.</summary>
    Label,

    /// <summary>The next opponent's short name.</summary>
    Opponent,

    /// <summary>The game's own word for home, away or neutral.</summary>
    Venue,

    /// <summary>The game's own days text, such as "In 4 days".</summary>
    Days,

    /// <summary>The match date with its weekday and no year, such as "Wed Aug 12th".</summary>
    Date,

    /// <summary>The team's full name, to tell two slots with the same team apart from two teams.</summary>
    Team,

    /// <summary>Where the team plays next, as a number: 1 home, 2 away, 3 neutral.</summary>
    Location,

    /// <summary>The full name of the team listed first in the next match.</summary>
    HomeTeam,

    /// <summary>The same number as <see cref="Location"/>, from the opponent's side.</summary>
    OpponentLocation,

    /// <summary>
    /// The match's short venue. It names the wrong side for youth teams, so it never shows; it
    /// goes empty when the match is gone, which nothing else here does in time.
    /// </summary>
    MatchSign,
}
