// SPDX-License-Identifier: GPL-3.0-only
namespace T7UI.Core.Settings;

/// <summary>General.Preset: the colour preset for T7UI's numbers (REQ-COL-02, REQ-SET-05).</summary>
public enum Preset
{
    /// <summary>The game's own attribute colours (the default, REQ-COL-01).</summary>
    Game,

    /// <summary>16+ orange, 11+ green, 6+ white, below 6 grey.</summary>
    KRoll93Style,

    /// <summary>A palette chosen in P6 with a recorded colour-blind check.</summary>
    ColourBlindSafe,
}
