// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core.Squad;

namespace T7UI.Core.MatchTiles;

/// <summary>
/// Decides what a match tile shows (REQ-MATCH-01): the coloured Condition % from the
/// same rule as the squad tables (SquadValueRule, D-045), and the game's own icon whenever the
/// game shows another icon in the condition switch. In a match an injured player keeps a normal
/// Condition value (a live UI dump, 2026-11-27: a 66 to 75 level icon beside the injury image), so the value
/// alone cannot tell an injury; the switch can. Pure: no game or Unity types.
/// </summary>
public static class MatchTileValueRule
{
    /// <summary>
    /// Number only when a value arrived (hasValue), it is a whole number from 0 to 100, and the
    /// game shows its own look nowhere in the switch (gameShowsOtherIcon false); otherwise GameIcon.
    /// The caller sets gameShowsOtherIcon when another icon shows, for example the injury image,
    /// or when the game hides, fades or removes the condition icon.
    /// </summary>
    public static SquadDisplay Decide(bool hasValue, bool isWhole, long value, bool gameShowsOtherIcon)
    {
        if (!hasValue || gameShowsOtherIcon)
        {
            return SquadDisplay.GameIcon;
        }

        return SquadValueRule.Decide(SquadCellKind.Condition, isWhole, value);
    }

    /// <summary>The text of a value Decide shows as a Number: the game's own percent form, "NN%" (SquadText.Percent).</summary>
    public static string Text(int value)
    {
        return SquadText.Percent(value);
    }
}
