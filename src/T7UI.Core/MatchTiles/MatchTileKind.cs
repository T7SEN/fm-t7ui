// SPDX-License-Identifier: GPL-3.0-only
namespace T7UI.Core.MatchTiles;

/// <summary>The shape of a squad bar tile on the live match screen, read from the tile's own elements (REQ-MATCH-01).</summary>
public enum MatchTileKind
{
    /// <summary>A shape T7UI does not know: the tile stays as the game shows it.</summary>
    None,

    /// <summary>
    /// The expanded bar (starters and the subs view): the condition switch sits in the tile's line
    /// (the game's SITemporaryClassOnChange) next to the rating and the body-language face.
    /// </summary>
    Expanded,

    /// <summary>The collapsed bar: the condition switch sits in its own small container, apart from the rating.</summary>
    Collapsed,
}
