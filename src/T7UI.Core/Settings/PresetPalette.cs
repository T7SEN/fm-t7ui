// SPDX-License-Identifier: GPL-3.0-only
namespace T7UI.Core.Settings;

/// <summary>
/// The fixed colours of the presets, all opaque (T7SEN, 2026-11-28). KRoll93Style takes its staff
/// colours from the game's own palette: grey #B7B7B9, white #FFFFFF, green #4EEB3D,
/// orange #F58207.
/// </summary>
public static class PresetPalette
{
    /// <summary>KRoll93Style staff attributes below 6, #B7B7B9.</summary>
    public static RgbaColour KRollGrey { get; } = new(0xB7, 0xB7, 0xB9, 0xFF);

    /// <summary>KRoll93Style staff attributes 6 to 10, #FFFFFF.</summary>
    public static RgbaColour KRollWhite { get; } = new(0xFF, 0xFF, 0xFF, 0xFF);

    /// <summary>KRoll93Style staff attributes 11 to 15, #4EEB3D.</summary>
    public static RgbaColour KRollGreen { get; } = new(0x4E, 0xEB, 0x3D, 0xFF);

    /// <summary>KRoll93Style staff attributes 16 and above, #F58207.</summary>
    public static RgbaColour KRollOrange { get; } = new(0xF5, 0x82, 0x07, 0xFF);
}
