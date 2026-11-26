// SPDX-License-Identifier: GPL-3.0-only
namespace T7UI.Core.StaffTable;

/// <summary>How a staff feature's applied state changed since the engine last applied it.</summary>
public enum SwitchChange
{
    /// <summary>Nothing to do.</summary>
    None,

    /// <summary>The feature is now on: changed cells must show numbers.</summary>
    TurnedOn,

    /// <summary>The feature is now off: changed cells must show the game's words again.</summary>
    TurnedOff,
}
