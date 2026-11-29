// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core.Settings;
using T7UI.Core.Squad;
using T7UI.Settings;

using UnityEngine;
using UnityEngine.UIElements;

namespace T7UI.Features.SquadCells;

/// <summary>
/// The colours of the squad numbers (REQ-SQUAD-01 to REQ-SQUAD-03, REQ-SQUAD-06, REQ-COL-03):
/// the bands in use for Condition, Sharpness and Jadedness (the user's checked override, else the
/// preset's), worked out once per settings check and kept as one Unity colour per band, so a
/// value never converts a colour (REQ-PERF-01). Main thread only.
/// </summary>
internal static class SquadColours
{
    private const int ScaleCount = 3;

    private static readonly ColourBands?[] Bands = new ColourBands?[ScaleCount];
    private static readonly StyleColor[]?[] Colours = new StyleColor[]?[ScaleCount];

    private static int s_settingsVersion = int.MinValue;

    /// <summary>Goes up by one at every refresh that changed a band, so a text knows its colour is from older settings.</summary>
    internal static int Generation { get; private set; }

    /// <summary>True while the colours match the last settings check.</summary>
    internal static bool IsCurrent => s_settingsVersion == T7UISettings.Version;

    /// <summary>No inline colour: the text takes the colour of the game's class.</summary>
    internal static StyleColor NoColour => new(StyleKeyword.Null);

    /// <summary>
    /// Works the bands and colours out again from the current settings. True when any band's
    /// thresholds or colours changed (always the first time); only then does the generation go
    /// up, so a settings save that changes no squad colour recolours nothing.
    /// </summary>
    internal static bool Refresh()
    {
        int version = T7UISettings.Version;
        Preset preset = T7UISettings.ActivePreset;
        bool changed = s_settingsVersion == int.MinValue;
        changed |= Fill(0, ValueScale.Condition, preset);
        changed |= Fill(1, ValueScale.Sharpness, preset);
        changed |= Fill(2, ValueScale.Jadedness, preset);
        s_settingsVersion = version;
        if (changed)
        {
            Generation++;
        }

        return changed;
    }

    /// <summary>The band of the value for a text of this kind; false when the kind has no bands in use.</summary>
    internal static bool TryBand(SquadCellKind kind, int value, out int band)
    {
        band = SquadCellLink.NoBand;
        int index = ScaleIndex(kind);
        ColourBands? bands = index < 0 ? null : Bands[index];
        if (bands is null)
        {
            return false;
        }

        band = bands.IndexOf(value);
        return true;
    }

    /// <summary>The colour of a band TryBand gave.</summary>
    internal static StyleColor Colour(SquadCellKind kind, int band)
    {
        int index = ScaleIndex(kind);
        StyleColor[]? colours = index < 0 ? null : Colours[index];
        return colours is not null && band >= 0 && band < colours.Length ? colours[band] : NoColour;
    }

    // True when the scale's bands differ from the cached ones; the cache is replaced either way.
    private static bool Fill(int index, ValueScale scale, Preset preset)
    {
        ColourBands? bands = SquadBands.Effective(scale, preset, T7UISettings.ColourOverride(scale));
        bool changed = !SameBands(Bands[index], bands);
        StyleColor[]? colours = null;
        if (bands is not null)
        {
            colours = new StyleColor[bands.Colours.Count];
            for (int i = 0; i < colours.Length; i++)
            {
                colours[i] = new StyleColor(ToUnity(bands.Colours[i]));
            }
        }

        Bands[index] = bands;
        Colours[index] = colours;
        return changed;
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

    private static int ScaleIndex(SquadCellKind kind)
    {
        return kind switch
        {
            SquadCellKind.Condition => 0,
            SquadCellKind.Sharpness => 1,
            SquadCellKind.Fatigue => 2,
            _ => -1,
        };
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
