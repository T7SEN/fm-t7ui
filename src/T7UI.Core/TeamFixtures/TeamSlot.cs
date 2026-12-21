// SPDX-License-Identifier: GPL-3.0-only
namespace T7UI.Core.TeamFixtures;

/// <summary>
/// The club's teams that get a row, in the order the rows sit in the box (REQ-FIX-01). The
/// first team and B teams have no slot.
/// </summary>
public enum TeamSlot
{
    /// <summary>The reserve team.</summary>
    Reserves,

    /// <summary>The youth team at the highest level.</summary>
    TopYouth,

    /// <summary>The youth team at the next level down.</summary>
    NextYouth,
}
