// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core.Settings;
using T7UI.Core.StaffTable;

namespace T7UI.Core.StaffNumbers;

/// <summary>
/// The preset colour rule for staff numbers (REQ-COL-02, REQ-COL-03). Only a shown number (a
/// whole number from 1 to 20) takes its band's colour; a band word, a value that goes back to the
/// game's word binding and a missing value clear it, so the game's coaching rating classes show
/// again. Scout assignment cells keep the game's look (D-035). Only the text colour is set,
/// never a background: the game shows no band box behind these numbers (D-062).
/// </summary>
public static class StaffColourRule
{
    /// <summary>True only for a shown number; every other action clears the colour.</summary>
    public static bool TakesBandColour(StaffValueAction action)
    {
        return action == StaffValueAction.ShowNumber;
    }

    /// <summary>True for the cell shapes a preset colours; false for the scout cells, which keep the game's look.</summary>
    public static bool ShapeTakesColour(StaffCellShape shape)
    {
        return shape is StaffCellShape.Profile or StaffCellShape.Table or StaffCellShape.DataTable;
    }

    /// <summary>
    /// The value of a shown number for its band lookup. Callers pass only values the value rule
    /// shows as numbers (1 to 20), so the casts never cut; anything else reads as 0.
    /// </summary>
    public static int ShownValue(StaffValueKind kind, long signedWhole, ulong unsignedWhole)
    {
        return kind switch
        {
            StaffValueKind.SignedWhole when StaffValueRule.IsShownAsNumber(signedWhole) => (int)signedWhole,
            StaffValueKind.UnsignedWhole when unsignedWhole <= StaffValueRule.Highest => (int)unsignedWhole,
            _ => 0,
        };
    }

    /// <summary>
    /// True when both band sets have the same thresholds and colours, or both are null. The
    /// record compares its lists by reference, so they are compared one by one.
    /// </summary>
    public static bool SameBands(ColourBands? old, ColourBands? now)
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
