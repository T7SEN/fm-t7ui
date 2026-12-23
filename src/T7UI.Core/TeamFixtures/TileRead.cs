// SPDX-License-Identifier: GPL-3.0-only
namespace T7UI.Core.TeamFixtures;

/// <summary>
/// The texts of one team as the game showed them in one step. A text that could not be read is
/// null.
/// </summary>
public sealed record TileRead(string? Label, string? Opponent, string? Venue, string? Days, string? Date)
{
    /// <summary>The team's full name.</summary>
    public string? Team { get; init; }

    /// <summary>The team's next location: 1 home, 2 away, 3 neutral.</summary>
    public string? Location { get; init; }

    /// <summary>The full name of the team listed first in the next match.</summary>
    public string? HomeTeam { get; init; }

    /// <summary>The opponent's next location.</summary>
    public string? OpponentLocation { get; init; }

    /// <summary>The game's own text for a team with no match ahead.</summary>
    public string? NoMatch { get; init; }
}
