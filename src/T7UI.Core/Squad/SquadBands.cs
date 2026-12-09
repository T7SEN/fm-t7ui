// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core.Settings;

namespace T7UI.Core.Squad;

/// <summary>
/// The default colour bands for Condition, Sharpness and Jadedness: the game's own band tables
/// and its own red to green colour scale (T7SEN, 2026-11-27, "Game's own bands"; finalised in
/// P6). Colours from the game's --colours-linear-scale-strong variables: 1 #FD5353, 2 #F96A2F,
/// 3 #F58207, 5 #FCD110, 7 #D4F021, 8 #B5ED28, 10 #4EEB3D, all opaque.
/// Condition: thresholds 51, 66, 76, 86; colours strong 1, 3, 5, 8, 10.
/// Sharpness: thresholds 15, 30, 45, 61, 73, 85; colours strong 1, 2, 3, 5, 7, 8, 10.
/// Jadedness: thresholds 1, 400, 600, 800; colours strong 10, 8, 5, 3, 1 (higher is more jaded).
/// A user override in the Colours section wins over these bands. The General.Preset setting of
/// P6 never changed them and was removed in 1.0.0-beta.2 (decision D-076).
/// </summary>
public static class SquadBands
{
    private static readonly RgbaColour Strong1 = new(0xFD, 0x53, 0x53, 0xFF);
    private static readonly RgbaColour Strong2 = new(0xF9, 0x6A, 0x2F, 0xFF);
    private static readonly RgbaColour Strong3 = new(0xF5, 0x82, 0x07, 0xFF);
    private static readonly RgbaColour Strong5 = new(0xFC, 0xD1, 0x10, 0xFF);
    private static readonly RgbaColour Strong7 = new(0xD4, 0xF0, 0x21, 0xFF);
    private static readonly RgbaColour Strong8 = new(0xB5, 0xED, 0x28, 0xFF);
    private static readonly RgbaColour Strong10 = new(0x4E, 0xEB, 0x3D, 0xFF);

    private static readonly ColourBands ConditionBands = Make(
        new[] { 51, 66, 76, 86 },
        new[] { Strong1, Strong3, Strong5, Strong8, Strong10 });

    private static readonly ColourBands SharpnessBands = Make(
        new[] { 15, 30, 45, 61, 73, 85 },
        new[] { Strong1, Strong2, Strong3, Strong5, Strong7, Strong8, Strong10 });

    private static readonly ColourBands JadednessBands = Make(
        new[] { 1, 400, 600, 800 },
        new[] { Strong10, Strong8, Strong5, Strong3, Strong1 });

    /// <summary>The Condition default bands (0 to 100 %).</summary>
    public static ColourBands Condition => ConditionBands;

    /// <summary>The Match Sharpness default bands (0 to 100 %).</summary>
    public static ColourBands Sharpness => SharpnessBands;

    /// <summary>The Jadedness default bands (-500 to 1000).</summary>
    public static ColourBands Jadedness => JadednessBands;

    /// <summary>
    /// The game's own bands for a squad scale; null for any scale that is not Condition,
    /// Sharpness or Jadedness.
    /// </summary>
    public static ColourBands? Default(ValueScale scale)
    {
        ArgumentNullException.ThrowIfNull(scale);

        // Record equality: a scale read back from elsewhere with the same name and range still matches.
        if (scale == ValueScale.Condition)
        {
            return ConditionBands;
        }

        if (scale == ValueScale.Sharpness)
        {
            return SharpnessBands;
        }

        if (scale == ValueScale.Jadedness)
        {
            return JadednessBands;
        }

        return null;
    }

    /// <summary>
    /// The bands in use for a squad scale: the user's checked Colours override when there is
    /// one, else Default. Null means "keep the game's own colours".
    /// </summary>
    public static ColourBands? Effective(ValueScale scale, ColourBands? userOverride)
    {
        ArgumentNullException.ThrowIfNull(scale);
        return userOverride ?? Default(scale);
    }

    private static ColourBands Make(int[] thresholds, RgbaColour[] colours)
    {
        // Read-only wrappers, as ColourSettings.Parse makes them, so the shared defaults cannot change.
        return new ColourBands(Array.AsReadOnly(thresholds), Array.AsReadOnly(colours));
    }
}
