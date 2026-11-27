// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core.StaffTable;

namespace T7UI.Core.Squad;

/// <summary>
/// The state each squad feature was last applied in, so the engine's frame step sees a switch
/// change exactly once each way and walks the tables only then (REQ-SET-02, REQ-PERF-01). A
/// removal the fail-safe asks for (REQ-CORE-04) counts as a switch-off. Same behaviour as
/// StaffSwitches, for the squad features.
/// </summary>
public sealed class SquadSwitches
{
    private bool _conditionApplied;
    private bool _jadednessApplied;
    private bool _conditionRemoval;
    private bool _jadednessRemoval;

    public SquadSwitches(bool conditionOn, bool jadednessOn)
    {
        _conditionApplied = conditionOn;
        _jadednessApplied = jadednessOn;
    }

    /// <summary>True while the feature's changes are meant to show.</summary>
    public bool IsApplied(SquadFeature feature)
    {
        return feature == SquadFeature.Jadedness ? _jadednessApplied : _conditionApplied;
    }

    /// <summary>Compares the feature's current state with the last applied one and records it; a pending removal of an applied feature gives TurnedOff first.</summary>
    public SwitchChange Update(SquadFeature feature, bool isOn)
    {
        if (TakeRemoval(feature) && IsApplied(feature))
        {
            SetApplied(feature, false);
            return SwitchChange.TurnedOff;
        }

        if (isOn == IsApplied(feature))
        {
            return SwitchChange.None;
        }

        SetApplied(feature, isOn);
        return isOn ? SwitchChange.TurnedOn : SwitchChange.TurnedOff;
    }

    /// <summary>Asks for the feature's changes to be removed at the next update.</summary>
    public void RequestRemove(SquadFeature feature)
    {
        if (feature == SquadFeature.Jadedness)
        {
            _jadednessRemoval = true;
        }
        else
        {
            _conditionRemoval = true;
        }
    }

    /// <summary>Marks the feature off at once and drops a pending removal. True when it was applied, so the caller removes its changes now.</summary>
    public bool ForceOff(SquadFeature feature)
    {
        _ = TakeRemoval(feature);
        if (!IsApplied(feature))
        {
            return false;
        }

        SetApplied(feature, false);
        return true;
    }

    private bool TakeRemoval(SquadFeature feature)
    {
        bool requested;
        if (feature == SquadFeature.Jadedness)
        {
            requested = _jadednessRemoval;
            _jadednessRemoval = false;
        }
        else
        {
            requested = _conditionRemoval;
            _conditionRemoval = false;
        }

        return requested;
    }

    private void SetApplied(SquadFeature feature, bool applied)
    {
        if (feature == SquadFeature.Jadedness)
        {
            _jadednessApplied = applied;
        }
        else
        {
            _conditionApplied = applied;
        }
    }
}
