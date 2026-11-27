// SPDX-License-Identifier: GPL-3.0-only
namespace T7UI.Core.Squad;

/// <summary>The player tables the squad features change, told apart by the list they bind.</summary>
public enum SquadTableKind
{
    /// <summary>Any other table: left as the game shows it.</summary>
    None,

    /// <summary>The Squad screen table (list team.FilteredPlayers, PlayerTableFactory). Rows are the players.</summary>
    Squad,

    /// <summary>The Tactics screen table outside a match (list Tactic.FilteredPlayers, TacticTeamSelectionTableFactory). Rows wrap the players; cells bind binding.Player.</summary>
    Tactics,
}
