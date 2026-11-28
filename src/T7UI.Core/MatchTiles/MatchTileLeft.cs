// SPDX-License-Identifier: GPL-3.0-only
namespace T7UI.Core.MatchTiles;

/// <summary>Why a tile kept the game's look; each reason is logged with its count at each report (MatchTileLeftCounts, rule A11, REQ-HEALTH-05).</summary>
public enum MatchTileLeft
{
    /// <summary>The tile's content did not appear within PendingFrames of the list binding it.</summary>
    NoContent,

    /// <summary>The condition switch's surroundings match neither the expanded nor the collapsed tile.</summary>
    UnknownShape,

    /// <summary>The condition switch holds no condition icon (for example a player injured from the start).</summary>
    NoIcon,

    /// <summary>The condition icon's binding could not be read.</summary>
    IconPathUnread,

    /// <summary>The condition icon's binding path does not end with Condition.</summary>
    NotConditionPath,

    /// <summary>The book's list or text limit was reached.</summary>
    BookFull,
}
