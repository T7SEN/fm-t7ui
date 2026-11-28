// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core.Settings;
using T7UI.Core.Squad;
using T7UI.Settings;

using UnityEngine;
using UnityEngine.UIElements;

namespace T7UI.Features.MatchTiles;

/// <summary>
/// The colours of the match tiles' Condition % (REQ-MATCH-01, REQ-COL-03): the Condition bands in
/// use (the user's checked ConditionThresholds and ConditionColours override, else the preset's,
/// D-044), worked out once per settings check and kept as one Unity colour per band, so a value
/// never converts a colour (REQ-PERF-01). Kept apart from the squad cells' colours, whose refresh
/// drives their own recolouring (D-043). Main thread only.
/// </summary>
internal static class MatchTileColours
{
    private static ColourBands? s_bands;
    private static StyleColor[]? s_colours;
    private static int s_settingsVersion = int.MinValue;

    /// <summary>Goes up by one at every refresh that changed a band, so a text knows its colour is from older settings.</summary>
    internal static int Generation { get; private set; }

    /// <summary>True while the colours match the last settings check.</summary>
    internal static bool IsCurrent => s_settingsVersion == T7UISettings.Version;

    /// <summary>
    /// Works the bands and colours out again from the current settings. True when the bands'
    /// thresholds or colours changed (always the first time); only then does the generation go up.
    /// </summary>
    internal static bool Refresh()
    {
        int version = T7UISettings.Version;
        ColourBands? bands = SquadBands.Effective(ValueScale.Condition, T7UISettings.ActivePreset, T7UISettings.ColourOverride(ValueScale.Condition));
        bool changed = s_settingsVersion == int.MinValue || !SameBands(s_bands, bands);
        StyleColor[]? colours = null;
        if (bands is not null)
        {
            colours = new StyleColor[bands.Colours.Count];
            for (int i = 0; i < colours.Length; i++)
            {
                RgbaColour colour = bands.Colours[i];
                colours[i] = new StyleColor(new Color { r = colour.R / 255f, g = colour.G / 255f, b = colour.B / 255f, a = colour.A / 255f });
            }
        }

        s_bands = bands;
        s_colours = colours;
        s_settingsVersion = version;
        if (changed)
        {
            Generation++;
        }

        return changed;
    }

    /// <summary>The band of a Condition value; false when no bands are in use.</summary>
    internal static bool TryBand(int value, out int band)
    {
        ColourBands? bands = s_bands;
        if (bands is null)
        {
            band = MatchTileLink.NoBand;
            return false;
        }

        band = bands.IndexOf(value);
        return true;
    }

    /// <summary>The colour of a band TryBand gave; no inline colour for an unknown band.</summary>
    internal static StyleColor Colour(int band)
    {
        StyleColor[]? colours = s_colours;
        return colours is not null && band >= 0 && band < colours.Length ? colours[band] : MatchTileStyles.NoColour;
    }

    // The record compares its lists by reference, so the thresholds and colours are compared one by one.
    private static bool SameBands(ColourBands? old, ColourBands? now)
    {
        if (old is null || now is null)
        {
            return old is null && now is null;
        }

        return SameList(old.Thresholds, now.Thresholds) && SameList(old.Colours, now.Colours);
    }

    private static bool SameList<T>(IReadOnlyList<T> a, IReadOnlyList<T> b)
        where T : IEquatable<T>
    {
        int count = a.Count;
        if (count != b.Count)
        {
            return false;
        }

        for (int i = 0; i < count; i++)
        {
            if (!a[i].Equals(b[i]))
            {
                return false;
            }
        }

        return true;
    }
}
