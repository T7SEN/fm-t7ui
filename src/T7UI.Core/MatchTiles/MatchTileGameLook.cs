// SPDX-License-Identifier: GPL-3.0-only
namespace T7UI.Core.MatchTiles;

/// <summary>
/// Why a linked tile shows the game's icon and no number when it decides, for the fact line
/// written once per reason (REQ-MATCH-01, rule A11), so an in-game round can tell the causes apart.
/// </summary>
public enum MatchTileGameLook
{
    /// <summary>Another child of the condition switch shows, for example the injury image.</summary>
    OtherIcon,

    /// <summary>The game hides the condition icon itself (display none).</summary>
    IconHidden,

    /// <summary>The game fades the condition icon out (opacity near 0).</summary>
    IconFaded,

    /// <summary>The condition switch holds no condition icon at the moment.</summary>
    NoIcon,
}
