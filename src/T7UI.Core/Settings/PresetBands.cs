// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core.Squad;

namespace T7UI.Core.Settings;

/// <summary>
/// The colour bands each preset gives the numbers T7UI shows (REQ-COL-02, REQ-COL-03; T7SEN,
/// 2026-11-28). Staff attributes: Game has none (staff numbers keep the game's coaching rating
/// colours), KRoll93Style 6, 11, 16 with grey, white, green, orange, ColourBlindSafe 6, 11, 16
/// with Cb1, Cb3, Cb5, Cb7. Condition, Sharpness and Jadedness: Game and KRoll93Style use the
/// game's own bands (<see cref="SquadBands"/>, decision D-044); ColourBlindSafe uses the same
/// thresholds with the <see cref="PresetPalette"/> colours. A user override in the Colours
/// section wins under every preset, the Game preset included. Every band set is made once with
/// read-only lists.
/// </summary>
public static class PresetBands
{
    private static readonly ColourBands KRollAttribute = Make(
        new[] { 6, 11, 16 },
        new[] { PresetPalette.KRollGrey, PresetPalette.KRollWhite, PresetPalette.KRollGreen, PresetPalette.KRollOrange });

    private static readonly ColourBands SafeAttribute = Make(
        new[] { 6, 11, 16 },
        new[] { PresetPalette.Cb1, PresetPalette.Cb3, PresetPalette.Cb5, PresetPalette.Cb7 });

    private static readonly ColourBands SafeCondition = Make(
        new[] { 51, 66, 76, 86 },
        new[] { PresetPalette.Cb1, PresetPalette.Cb3, PresetPalette.Cb4, PresetPalette.Cb5, PresetPalette.Cb7 });

    private static readonly ColourBands SafeSharpness = Make(
        new[] { 15, 30, 45, 61, 73, 85 },
        new[] { PresetPalette.Cb1, PresetPalette.Cb2, PresetPalette.Cb3, PresetPalette.Cb4, PresetPalette.Cb5, PresetPalette.Cb6, PresetPalette.Cb7 });

    // Higher is more jaded, so the colours run from good to bad.
    private static readonly ColourBands SafeJadedness = Make(
        new[] { 1, 400, 600, 800 },
        new[] { PresetPalette.Cb7, PresetPalette.Cb5, PresetPalette.Cb4, PresetPalette.Cb3, PresetPalette.Cb1 });

    /// <summary>
    /// The staff attribute bands (1 to 20) of the preset: null for Game (the game's own colours)
    /// and for a value that is not a defined preset.
    /// </summary>
    public static ColourBands? AttributeDefault(Preset preset)
    {
        return preset switch
        {
            Preset.KRoll93Style => KRollAttribute,
            Preset.ColourBlindSafe => SafeAttribute,
            _ => null,
        };
    }

    /// <summary>
    /// The preset's bands for Condition, Sharpness or Jadedness. Null for ValueScale.Attribute
    /// and for any other scale. A value that is not a defined preset reads as Game.
    /// </summary>
    public static ColourBands? SquadDefault(ValueScale scale, Preset preset)
    {
        ArgumentNullException.ThrowIfNull(scale);
        bool safe = preset == Preset.ColourBlindSafe;

        // Record equality: a scale read back from elsewhere with the same name and range still matches.
        if (scale == ValueScale.Condition)
        {
            return safe ? SafeCondition : SquadBands.Condition;
        }

        if (scale == ValueScale.Sharpness)
        {
            return safe ? SafeSharpness : SquadBands.Sharpness;
        }

        if (scale == ValueScale.Jadedness)
        {
            return safe ? SafeJadedness : SquadBands.Jadedness;
        }

        return null;
    }

    /// <summary>
    /// The bands in use: the user's checked override when there is one, else the preset's
    /// attribute or squad bands. Null means "keep the game's own colours".
    /// </summary>
    public static ColourBands? Effective(ValueScale scale, Preset preset, ColourBands? userOverride)
    {
        ArgumentNullException.ThrowIfNull(scale);
        if (userOverride is not null)
        {
            return userOverride;
        }

        return scale == ValueScale.Attribute ? AttributeDefault(preset) : SquadDefault(scale, preset);
    }

    private static ColourBands Make(int[] thresholds, RgbaColour[] colours)
    {
        // Read-only wrappers, as ColourSettings.Parse makes them, so the shared bands cannot change.
        return new ColourBands(Array.AsReadOnly(thresholds), Array.AsReadOnly(colours));
    }
}
