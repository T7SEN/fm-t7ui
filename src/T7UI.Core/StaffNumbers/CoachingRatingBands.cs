// SPDX-License-Identifier: GPL-3.0-only
using System.Globalization;

namespace T7UI.Core.StaffNumbers;

/// <summary>
/// The staff attribute bands FM27 colours with: the class <c>coaching-rating-&lt;band&gt;</c> is
/// chosen from the attribute's number through the game's data collection, whose bands end at
/// 0, 3, 6, 9, 11, 14, 17, 19 and 999. Used only to check what the screen shows; the number
/// itself always comes from the bound data (REQ-CORE-06).
/// </summary>
public static class CoachingRatingBands
{
    /// <summary>The start of every band class name.</summary>
    public const string ClassPrefix = "coaching-rating-";

    private static readonly string[] Names =
    {
        "none", "unsuited", "reasonable", "competent", "average", "good", "very-good", "outstanding", "elite",
    };

    // Inclusive upper end of each band, in the same order as Names.
    private static readonly int[] Ends = { 0, 3, 6, 9, 11, 14, 17, 19, 999 };

    /// <summary>The band index for a number, or -1 above the last band.</summary>
    public static int BandOf(int value)
    {
        for (int i = 0; i < Ends.Length; i++)
        {
            if (value <= Ends[i])
            {
                return i;
            }
        }

        return -1;
    }

    /// <summary>The band index a class name stands for, or -1 for any other class.</summary>
    public static int BandOfClass(string? className)
    {
        if (className is null || !className.StartsWith(ClassPrefix, StringComparison.Ordinal))
        {
            return -1;
        }

        for (int i = 0; i < Names.Length; i++)
        {
            if (string.CompareOrdinal(className, ClassPrefix.Length, Names[i], 0, int.MaxValue) == 0)
            {
                return i;
            }
        }

        return -1;
    }

    /// <summary>True when the class names one of the coaching rating bands.</summary>
    public static bool IsBandClass(string? className)
    {
        return BandOfClass(className) >= 0;
    }

    /// <summary>
    /// Reads shown text as a whole number in invariant digits, for the check only. Signs, decimals,
    /// group separators and any other text are refused.
    /// </summary>
    public static bool TryParseShown(string? text, out int value)
    {
        value = 0;
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        return int.TryParse(text.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out value);
    }

    /// <summary>Compares the shown text with the band class the element carries.</summary>
    public static BandCheck Check(string? shownText, string? bandClass)
    {
        if (!TryParseShown(shownText, out int value))
        {
            return BandCheck.NotANumber;
        }

        int band = BandOfClass(bandClass);
        if (band < 0)
        {
            return BandCheck.NoBandClass;
        }

        return BandOf(value) == band ? BandCheck.Fits : BandCheck.Mismatch;
    }
}
