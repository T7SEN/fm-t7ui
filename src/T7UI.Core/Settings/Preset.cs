// SPDX-License-Identifier: GPL-3.0-only
namespace T7UI.Core.Settings;

/// <summary>
/// General.Preset: the colours of the numbers T7UI shows (REQ-COL-02, REQ-SET-05). It colours
/// staff numbers (staff profile and staff search), Condition, Sharpness, Jadedness and the match
/// tiles. Player attributes keep the colours chosen in the game's Preferences under every preset.
/// The bands are in <see cref="PresetBands"/>.
/// </summary>
public enum Preset
{
    /// <summary>
    /// The game's own colours (the default, REQ-COL-01): staff numbers keep the game's coaching
    /// rating colours and the squad values use the game's own bands (decision D-044).
    /// </summary>
    Game,

    /// <summary>
    /// Staff attributes 16+ orange, 11+ green, 6+ white, below 6 grey, from the game's own
    /// palette; the squad values keep the game's own bands.
    /// </summary>
    KRoll93Style,

    /// <summary>
    /// Orange for low to blue for high, readable with protanopia and deuteranopia, for players
    /// who leave the game's Colour Blind Mode off. That mode is a filter over the whole screen,
    /// so it also changes these colours.
    /// </summary>
    ColourBlindSafe,
}
