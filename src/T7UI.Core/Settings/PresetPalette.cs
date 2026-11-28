// SPDX-License-Identifier: GPL-3.0-only
namespace T7UI.Core.Settings;

/// <summary>
/// The fixed colours of the presets, all opaque (T7SEN, 2026-11-28). ColourBlindSafe runs from
/// bad to good: Cb1 #CD6E6B, Cb2 #E8801D, Cb3 #FFDE6F, Cb4 #FAF4E6, Cb5 #89E9FE, Cb6 #53B9F7,
/// Cb7 #4F83FF, so low values are warm and high values blue, never red against green.
/// KRoll93Style takes its staff colours from the game's own palette: grey #B7B7B9,
/// white #FFFFFF, green #4EEB3D, orange #F58207.
/// </summary>
public static class PresetPalette
{
    /// <summary>ColourBlindSafe step 1 (worst), #CD6E6B.</summary>
    public static RgbaColour Cb1 { get; } = new(0xCD, 0x6E, 0x6B, 0xFF);

    /// <summary>ColourBlindSafe step 2, #E8801D.</summary>
    public static RgbaColour Cb2 { get; } = new(0xE8, 0x80, 0x1D, 0xFF);

    /// <summary>ColourBlindSafe step 3, #FFDE6F.</summary>
    public static RgbaColour Cb3 { get; } = new(0xFF, 0xDE, 0x6F, 0xFF);

    /// <summary>ColourBlindSafe step 4 (middle), #FAF4E6.</summary>
    public static RgbaColour Cb4 { get; } = new(0xFA, 0xF4, 0xE6, 0xFF);

    /// <summary>ColourBlindSafe step 5, #89E9FE.</summary>
    public static RgbaColour Cb5 { get; } = new(0x89, 0xE9, 0xFE, 0xFF);

    /// <summary>ColourBlindSafe step 6, #53B9F7.</summary>
    public static RgbaColour Cb6 { get; } = new(0x53, 0xB9, 0xF7, 0xFF);

    /// <summary>ColourBlindSafe step 7 (best), #4F83FF.</summary>
    public static RgbaColour Cb7 { get; } = new(0x4F, 0x83, 0xFF, 0xFF);

    /// <summary>KRoll93Style staff attributes below 6, #B7B7B9.</summary>
    public static RgbaColour KRollGrey { get; } = new(0xB7, 0xB7, 0xB9, 0xFF);

    /// <summary>KRoll93Style staff attributes 6 to 10, #FFFFFF.</summary>
    public static RgbaColour KRollWhite { get; } = new(0xFF, 0xFF, 0xFF, 0xFF);

    /// <summary>KRoll93Style staff attributes 11 to 15, #4EEB3D.</summary>
    public static RgbaColour KRollGreen { get; } = new(0x4E, 0xEB, 0x3D, 0xFF);

    /// <summary>KRoll93Style staff attributes 16 and above, #F58207.</summary>
    public static RgbaColour KRollOrange { get; } = new(0xF5, 0x82, 0x07, 0xFF);
}
