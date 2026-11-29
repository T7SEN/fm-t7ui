// SPDX-License-Identifier: GPL-3.0-only
namespace T7UI.Core.StaffNumbers;

/// <summary>
/// A copy of the staff attribute bands of FM27 27.1.1: the game picks a staff level class from
/// the attribute's number through its data collection, whose bands end at 0, 3, 6, 9, 11, 14,
/// 17, 19 and 999. Used only to cross-check the staff search level ranges for the log; the
/// number itself always comes from the bound data (REQ-CORE-06).
/// </summary>
public static class CoachingRatingBands
{
    // Inclusive upper end of each band, from the lowest band (index 0) to the highest (index 8).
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
}
