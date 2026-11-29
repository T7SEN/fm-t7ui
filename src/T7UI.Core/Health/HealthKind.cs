// SPDX-License-Identifier: GPL-3.0-only
namespace T7UI.Core.Health;

/// <summary>The state of one feature as the badge, the health panel and the self-check report show it.</summary>
public enum HealthKind
{
    /// <summary>Switched on, nothing failed, but it has not applied yet in this session (its screen has not opened).</summary>
    Unverified,

    /// <summary>Switched on and it applied successfully at least once since it was last switched on.</summary>
    Ok,

    /// <summary>Switched off in the settings: the feature switch, General.Enabled, or every one of its Screens switches (D-059). Not a failure.</summary>
    Off,

    /// <summary>Switched off for the session by the fail-safe or a failed resolve, with a reason.</summary>
    Disabled,
}
