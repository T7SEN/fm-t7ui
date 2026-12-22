// SPDX-License-Identifier: GPL-3.0-only
namespace T7UI.Core.TeamFixtures;

/// <summary>The five texts of a row, each read from the game's data (REQ-FIX-02).</summary>
public enum TilePart
{
    /// <summary>The team's short name, as the game words it.</summary>
    Label,

    /// <summary>The next opponent's short name.</summary>
    Opponent,

    /// <summary>Home or away, as the game's short word.</summary>
    Venue,

    /// <summary>The game's own days text, such as "In 4 days".</summary>
    Days,

    /// <summary>The match date with its weekday and no year, such as "Wed Aug 12th".</summary>
    Date,
}
