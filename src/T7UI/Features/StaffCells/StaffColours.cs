// SPDX-License-Identifier: GPL-3.0-only
using SI.Bindable;

using T7UI.Core.Settings;
using T7UI.Core.StaffNumbers;
using T7UI.Settings;

using UnityEngine;
using UnityEngine.UIElements;

namespace T7UI.Features.StaffCells;

/// <summary>
/// The preset colours of the staff numbers (REQ-COL-02, REQ-COL-03): the attribute bands in use
/// (the user's checked override, else the preset's), worked out once per settings check and kept
/// as one Unity text colour per band, so a value never converts a colour (REQ-PERF-01). T7UI sets
/// only the text colour, never a background (D-062). Under the Game preset with no override there
/// are no bands and the numbers keep the game's own coaching rating colours. Main thread only.
/// </summary>
internal static class StaffColours
{
    private static ColourBands? s_bands;
    private static StyleColor[]? s_text;
    private static int s_settingsVersion = int.MinValue;

    /// <summary>Goes up by one at every change of the bands, so a coloured text knows its colour is old.</summary>
    internal static int Generation { get; private set; }

    /// <summary>True while the colours match the last settings check.</summary>
    internal static bool IsCurrent => s_settingsVersion == T7UISettings.Version;

    /// <summary>True while a preset or override colours the staff numbers.</summary>
    internal static bool Active => s_bands is not null;

    /// <summary>No inline colour: the text takes the colour of the game's classes.</summary>
    internal static StyleColor NoColour => new(StyleKeyword.Null);

    /// <summary>
    /// True during the walk after the colours were switched on from the game's own: each number
    /// cell already shown is bound again once, so its value arrives and takes its colour.
    /// </summary>
    internal static bool RebindWalk { get; set; }

    /// <summary>How many cells the last rebind walk bound again.</summary>
    internal static int Rebound { get; set; }

    /// <summary>
    /// Works the bands out again from the current settings. True when the thresholds or colours
    /// changed (always the first time); only then does the generation go up, so a settings save
    /// that changes no staff colour recolours nothing.
    /// </summary>
    internal static bool Refresh()
    {
        int version = T7UISettings.Version;
        ColourBands? bands = PresetBands.Effective(ValueScale.Attribute, T7UISettings.ActivePreset, T7UISettings.ColourOverride(ValueScale.Attribute));
        bool changed = s_settingsVersion == int.MinValue || !StaffColourRule.SameBands(s_bands, bands);
        s_settingsVersion = version;
        if (!changed)
        {
            return false;
        }

        StyleColor[]? text = null;
        if (bands is not null)
        {
            int count = bands.Colours.Count;
            text = new StyleColor[count];
            for (int i = 0; i < count; i++)
            {
                RgbaColour colour = bands.Colours[i];
                text[i] = new StyleColor(ToUnity(colour));
            }
        }

        s_bands = bands;
        s_text = text;
        Generation++;
        return true;
    }

    /// <summary>The band of a shown number; false while no bands are in use.</summary>
    internal static bool TryBand(int value, out int band)
    {
        ColourBands? bands = s_bands;
        if (bands is null)
        {
            band = StaffColourLink.NoBand;
            return false;
        }

        band = bands.IndexOf(value);
        return true;
    }

    /// <summary>The text colour of a band TryBand gave.</summary>
    internal static StyleColor TextColour(int band)
    {
        StyleColor[]? colours = s_text;
        return colours is not null && band >= 0 && band < colours.Length ? colours[band] : NoColour;
    }

    /// <summary>
    /// In the rebind walk only: binds a number text again so the game sends its value once more.
    /// The same unbind and bind pair a binding swap makes, without changing the binding.
    /// </summary>
    internal static void RebindIfWalking(SIText text)
    {
        if (!RebindWalk || !StaffTexts.IsBound(text))
        {
            return;
        }

        text.UnbindFromData();
        text.BindToData();
        Rebound++;
    }

    private static Color ToUnity(RgbaColour colour)
    {
        return new Color
        {
            r = colour.R / 255f,
            g = colour.G / 255f,
            b = colour.B / 255f,
            a = colour.A / 255f,
        };
    }
}
