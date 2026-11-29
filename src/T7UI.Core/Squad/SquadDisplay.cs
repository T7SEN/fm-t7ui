// SPDX-License-Identifier: GPL-3.0-only
namespace T7UI.Core.Squad;

/// <summary>What a squad cell shows for one value.</summary>
public enum SquadDisplay
{
    /// <summary>T7UI's coloured text (a percentage or the jadedness number); the game's icon is hidden.</summary>
    Number,

    /// <summary>The game's own icon and no T7UI text: an injured player, a missing value or one outside the scale, never a wrong number.</summary>
    GameIcon,
}
