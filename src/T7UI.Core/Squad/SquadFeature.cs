// SPDX-License-Identifier: GPL-3.0-only
namespace T7UI.Core.Squad;

/// <summary>The two user features the squad cell engine serves.</summary>
public enum SquadFeature
{
    /// <summary>Feature 3, squad-condition: Condition and Match Sharpness as coloured %, the injury icon, the Morale word and full headers (REQ-SQUAD-01 to REQ-SQUAD-05).</summary>
    Condition,

    /// <summary>Feature 9, jadedness: the jadedness number in the game's Fatigue column (REQ-SQUAD-06).</summary>
    Jadedness,
}
