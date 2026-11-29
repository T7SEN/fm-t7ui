// SPDX-License-Identifier: GPL-3.0-only
namespace T7UI.Core.Squad;

/// <summary>
/// Decides what a squad cell shows for the value the game bound (REQ-SQUAD-01 to REQ-SQUAD-03,
/// REQ-SQUAD-06). A value T7UI cannot show truthfully keeps the game's own icon, never a wrong
/// number or 0. Pure: no game or Unity types.
/// </summary>
public static class SquadValueRule
{
    private const long PercentMin = 0;
    private const long PercentMax = 100;

    // ValueScale.Jadedness, as constants so the cell bind reads no static object.
    private const long JadednessMin = -500;
    private const long JadednessMax = 1000;

    /// <summary>
    /// Condition: a whole number from 0 to 100 is a Number; anything else, including the game's -1
    /// for an injured player (its injury icon), is GameIcon. Sharpness: a whole number from 0 to
    /// 100 is a Number, else GameIcon. Fatigue: a whole number from -500 to 1000
    /// (ValueScale.Jadedness) is a Number, else GameIcon. A value that is not a whole number
    /// (isWhole false) is GameIcon. MoraleWord, MoraleIcon and None throw
    /// ArgumentOutOfRangeException: they have no value rule.
    /// </summary>
    public static SquadDisplay Decide(SquadCellKind kind, bool isWhole, long value)
    {
        // The kind is checked first so a caller bug shows even when the value is not whole.
        bool inRange = kind switch
        {
            SquadCellKind.Condition or SquadCellKind.Sharpness => value is >= PercentMin and <= PercentMax,
            SquadCellKind.Fatigue => value is >= JadednessMin and <= JadednessMax,
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "The kind has no value rule."),
        };

        return isWhole && inRange ? SquadDisplay.Number : SquadDisplay.GameIcon;
    }
}
