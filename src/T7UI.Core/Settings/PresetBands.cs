// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core.Squad;

namespace T7UI.Core.Settings;

/// <summary>
/// The colour bands each preset gives the numbers T7UI shows (REQ-COL-02, REQ-COL-03; T7SEN,
/// 2026-11-28). Staff attributes: Game has none (staff numbers keep the game's coaching rating
/// colours), KRoll93Style 6, 11, 16 with grey, white, green, orange. Condition, Sharpness and
/// Jadedness use the game's own bands under every preset (<see cref="SquadBands"/>, decision
/// D-044). A user override in the Colours section wins under every preset, the Game preset
/// included. Every band set is made once with read-only lists.
/// </summary>
public static class PresetBands
{
    private static readonly ColourBands KRollAttribute = Make(
        new[] { 6, 11, 16 },
        new[] { PresetPalette.KRollGrey, PresetPalette.KRollWhite, PresetPalette.KRollGreen, PresetPalette.KRollOrange });

    /// <summary>
    /// The staff attribute bands (1 to 20) of the preset: null for Game (the game's own colours)
    /// and for a value that is not a defined preset.
    /// </summary>
    public static ColourBands? AttributeDefault(Preset preset)
    {
        return preset switch
        {
            Preset.KRoll93Style => KRollAttribute,
            _ => null,
        };
    }

    /// <summary>
    /// The preset's bands for Condition, Sharpness or Jadedness: the game's own bands under every
    /// preset, so the preset does not change the result. Null for ValueScale.Attribute and for any
    /// other scale.
    /// </summary>
    public static ColourBands? SquadDefault(ValueScale scale, Preset preset)
    {
        ArgumentNullException.ThrowIfNull(scale);

        // Record equality: a scale read back from elsewhere with the same name and range still matches.
        if (scale == ValueScale.Condition)
        {
            return SquadBands.Condition;
        }

        if (scale == ValueScale.Sharpness)
        {
            return SquadBands.Sharpness;
        }

        if (scale == ValueScale.Jadedness)
        {
            return SquadBands.Jadedness;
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
