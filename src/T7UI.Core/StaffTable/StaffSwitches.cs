// SPDX-License-Identifier: GPL-3.0-only
namespace T7UI.Core.StaffTable;

/// <summary>
/// The state each staff feature was last applied in, so the engine's frame step sees a switch
/// change exactly once each way and does its bounded walk only then, never per frame (REQ-SET-02,
/// REQ-PERF-01). A removal the fail-safe asks for (REQ-CORE-04) counts as a switch-off.
/// </summary>
public sealed class StaffSwitches
{
    private bool _numbersApplied;
    private bool _searchApplied;
    private bool _numbersRemoval;
    private bool _searchRemoval;

    public StaffSwitches(bool numbersOn, bool searchOn)
    {
        _numbersApplied = numbersOn;
        _searchApplied = searchOn;
    }

    /// <summary>True while the feature's cells are meant to show numbers.</summary>
    public bool IsApplied(StaffFeature feature)
    {
        return feature == StaffFeature.Search ? _searchApplied : _numbersApplied;
    }

    /// <summary>Compares the feature's current state with the last applied one and records it.</summary>
    public SwitchChange Update(StaffFeature feature, bool isOn)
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

    /// <summary>Asks for the feature's cells to go back to words at the next update.</summary>
    public void RequestRemove(StaffFeature feature)
    {
        if (feature == StaffFeature.Search)
        {
            _searchRemoval = true;
        }
        else
        {
            _numbersRemoval = true;
        }
    }

    /// <summary>Marks the feature off at once. True when it was applied, so the caller removes its changes now.</summary>
    public bool ForceOff(StaffFeature feature)
    {
        _ = TakeRemoval(feature);
        if (!IsApplied(feature))
        {
            return false;
        }

        SetApplied(feature, false);
        return true;
    }

    private bool TakeRemoval(StaffFeature feature)
    {
        bool requested;
        if (feature == StaffFeature.Search)
        {
            requested = _searchRemoval;
            _searchRemoval = false;
        }
        else
        {
            requested = _numbersRemoval;
            _numbersRemoval = false;
        }

        return requested;
    }

    private void SetApplied(StaffFeature feature, bool applied)
    {
        if (feature == StaffFeature.Search)
        {
            _searchApplied = applied;
        }
        else
        {
            _numbersApplied = applied;
        }
    }
}
