// SPDX-License-Identifier: GPL-3.0-only
namespace T7UI.Core.Settings;

/// <summary>
/// Thresholds going up and one more colour than thresholds. Colours[0] is for values below
/// Thresholds[0]; Colours[i] for values from Thresholds[i - 1] up to below Thresholds[i]; the
/// last colour for values at or above the last threshold. For example 51, 66, 76, 86 with five
/// colours from red to green are the game's own Condition bands.
/// </summary>
public sealed record ColourBands(IReadOnlyList<int> Thresholds, IReadOnlyList<RgbaColour> Colours)
{
    /// <summary>The colour of the band the value falls in.</summary>
    public RgbaColour For(int value)
    {
        return Colours[IndexOf(value)];
    }

    /// <summary>
    /// The index of the band the value falls in, 0 to Thresholds.Count: the index of the first
    /// threshold the value is below, else Thresholds.Count. A caller that caches one colour per
    /// band uses it to pick the cached one.
    /// </summary>
    public int IndexOf(int value)
    {
        // Runs for every coloured cell: at most ten thresholds, no allocation.
        int count = Thresholds.Count;
        for (int i = 0; i < count; i++)
        {
            if (value < Thresholds[i])
            {
                return i;
            }
        }

        return count;
    }
}
