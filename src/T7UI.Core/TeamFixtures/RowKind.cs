// SPDX-License-Identifier: GPL-3.0-only
namespace T7UI.Core.TeamFixtures;

/// <summary>What a team's row is (REQ-FIX-03).</summary>
public enum RowKind
{
    /// <summary>The club has no such team, or nothing about it was read: no row.</summary>
    None,

    /// <summary>The team has a next match.</summary>
    Match,

    /// <summary>The team has no match ahead.</summary>
    NoMatch,

    /// <summary>No team could be read at all: a row of dashes keeps the box in place.</summary>
    Empty,
}
