// SPDX-License-Identifier: GPL-3.0-only
namespace T7UI.Core.StaffNumbers;

/// <summary>
/// The value rule for staff attribute numbers (decision D-032): a number shows only when the
/// bound value is a whole number from 1 to 20. Any other whole number shows the game's own word
/// for its band, a fraction or a value that is not a number goes back to the game's own word
/// binding, and no value at all leaves the cell empty as the game shows it. A cell never shows
/// 0, a fraction or a number the game would not show (REQ-STAFF-01, REQ-CORE-06). The word itself
/// always comes from the game's data, never from this class.
/// </summary>
public static class StaffValueRule
{
    /// <summary>The lowest value shown as a number.</summary>
    public const int Lowest = 1;

    /// <summary>The highest value shown as a number.</summary>
    public const int Highest = 20;

    /// <summary>True when a whole number is shown as itself.</summary>
    public static bool IsShownAsNumber(long value)
    {
        return value >= Lowest && value <= Highest;
    }

    /// <summary>
    /// Decides what the cell shows. <paramref name="bandInput"/> is the value to look the game's
    /// word up with (clamped to the int range the game's band lookup takes); it is 0 when the
    /// cell does not show a band word.
    /// </summary>
    public static StaffValueAction Decide(StaffValueKind kind, long signedWhole, ulong unsignedWhole, out int bandInput)
    {
        switch (kind)
        {
            case StaffValueKind.SignedWhole:
                bandInput = Clamp(signedWhole);
                return IsShownAsNumber(signedWhole) ? StaffValueAction.ShowNumber : StaffValueAction.ShowBandWord;
            case StaffValueKind.UnsignedWhole:
                bandInput = unsignedWhole > int.MaxValue ? int.MaxValue : (int)unsignedWhole;
                return unsignedWhole <= Highest && IsShownAsNumber((long)unsignedWhole)
                    ? StaffValueAction.ShowNumber
                    : StaffValueAction.ShowBandWord;
            case StaffValueKind.Missing:
                bandInput = 0;
                return StaffValueAction.LeaveAsShown;
            default:
                bandInput = 0;
                return StaffValueAction.UseGameBinding;
        }
    }

    private static int Clamp(long value)
    {
        if (value > int.MaxValue)
        {
            return int.MaxValue;
        }

        return value < int.MinValue ? int.MinValue : (int)value;
    }
}
