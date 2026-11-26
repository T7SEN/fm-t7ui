// SPDX-License-Identifier: GPL-3.0-only
using System.Globalization;

namespace T7UI.Core.Settings;

/// <summary>
/// Validates the Colours section of the settings: each value
/// kind has "{Name}Thresholds" (whole numbers going up, comma separated) and "{Name}Colours"
/// ("#RRGGBBAA" values, comma separated, one more than the thresholds). Both empty means no
/// override.
/// </summary>
public static class ColourSettings
{
    private const int MaxThresholds = 10;
    private const string ThresholdsSuffix = "Thresholds";
    private const string ColoursSuffix = "Colours";

    /// <summary>
    /// Reads one pair. Rules, checked in this order: both blank: valid, no override. Only one
    /// blank: invalid, BadKey is the blank one. Thresholds: 1 to 10 whole numbers, spaces
    /// allowed around commas, each above scale.Min and at most scale.Max, each above the one
    /// before; otherwise BadKey is "{Name}Thresholds". Colours: each must parse with
    /// RgbaColour.TryParse and the count must be thresholds + 1; otherwise BadKey is
    /// "{Name}Colours". Problems are short English text without dashes, for example
    /// "needs 4 colours for 3 thresholds".
    /// </summary>
    public static ColourParse Parse(ValueScale scale, string? thresholdsText, string? coloursText)
    {
        ArgumentNullException.ThrowIfNull(scale);
        bool noThresholds = string.IsNullOrWhiteSpace(thresholdsText);
        bool noColours = string.IsNullOrWhiteSpace(coloursText);
        if (noThresholds && noColours)
        {
            return new ColourParse(null, null, null);
        }

        string thresholdsKey = scale.Name + ThresholdsSuffix;
        string coloursKey = scale.Name + ColoursSuffix;
        if (noThresholds || noColours)
        {
            return Invalid(noThresholds ? thresholdsKey : coloursKey, "set both the thresholds and the colours, or leave both empty");
        }

        string? problem = ReadThresholds(scale, thresholdsText!, out int[] thresholds);
        if (problem is not null)
        {
            return Invalid(thresholdsKey, problem);
        }

        problem = ReadColours(coloursText!, thresholds.Length, out RgbaColour[] colours);
        if (problem is not null)
        {
            return Invalid(coloursKey, problem);
        }

        // Read-only wrappers keep the bands from changing after the check.
        ColourBands bands = new(Array.AsReadOnly(thresholds), Array.AsReadOnly(colours));
        return new ColourParse(bands, null, null);
    }

    private static ColourParse Invalid(string badKey, string problem)
    {
        return new ColourParse(null, badKey, problem);
    }

    private static string? ReadThresholds(ValueScale scale, string text, out int[] thresholds)
    {
        string[] items = text.Split(',');
        thresholds = new int[items.Length];
        for (int i = 0; i < items.Length; i++)
        {
            // Invariant digits and sign, so the file reads the same in every Windows language.
            if (!int.TryParse(items[i].Trim(), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out thresholds[i]))
            {
                return "thresholds must be whole numbers, comma separated";
            }
        }

        if (thresholds.Length > MaxThresholds)
        {
            return "between 1 and " + MaxThresholds.ToString(CultureInfo.InvariantCulture) + " thresholds";
        }

        foreach (int threshold in thresholds)
        {
            if (threshold <= scale.Min || threshold > scale.Max)
            {
                return "each threshold must be above " + scale.Min.ToString(CultureInfo.InvariantCulture)
                    + " and at most " + scale.Max.ToString(CultureInfo.InvariantCulture);
            }
        }

        for (int i = 1; i < thresholds.Length; i++)
        {
            if (thresholds[i] <= thresholds[i - 1])
            {
                return "thresholds must go up";
            }
        }

        return null;
    }

    private static string? ReadColours(string text, int thresholdCount, out RgbaColour[] colours)
    {
        string[] items = text.Split(',');
        colours = new RgbaColour[items.Length];
        for (int i = 0; i < items.Length; i++)
        {
            if (!RgbaColour.TryParse(items[i], out colours[i]))
            {
                return "colours must be #RRGGBBAA";
            }
        }

        if (colours.Length != thresholdCount + 1)
        {
            string needed = (thresholdCount + 1).ToString(CultureInfo.InvariantCulture);
            string count = thresholdCount.ToString(CultureInfo.InvariantCulture);
            return "needs " + needed + " colours for " + count + (thresholdCount == 1 ? " threshold" : " thresholds");
        }

        return null;
    }
}
