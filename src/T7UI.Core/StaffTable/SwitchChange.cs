// SPDX-License-Identifier: GPL-3.0-only
namespace T7UI.Core.StaffTable;

/// <summary>How a feature's applied state changed since its engine last applied it (staff and squad features).</summary>
public enum SwitchChange
{
    /// <summary>Nothing to do.</summary>
    None,

    /// <summary>The feature is now on: changed cells must show T7UI's values.</summary>
    TurnedOn,

    /// <summary>The feature is now off: changed cells must show the game's own look again.</summary>
    TurnedOff,
}
