// SPDX-License-Identifier: GPL-3.0-only
namespace T7UI.Core.TeamFixtures;

/// <summary>How much of a row the box shows, from the widest form to the narrowest (REQ-FIX-04).</summary>
public enum BlockForm
{
    /// <summary>Team, opponent with venue, date and days.</summary>
    Full,

    /// <summary>Without the date.</summary>
    NoDate,

    /// <summary>Only the team and the opponent with its venue.</summary>
    TeamAndOpponent,
}
