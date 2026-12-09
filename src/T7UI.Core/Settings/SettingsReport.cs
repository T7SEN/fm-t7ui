// SPDX-License-Identifier: GPL-3.0-only
namespace T7UI.Core.Settings;

/// <summary>
/// The settings the self-check report lists (REQ-HEALTH-01): the value kinds with a colour
/// override in use (scale names, for example "Condition"), the screen switches and whether
/// General.DebugLog is on.
/// </summary>
public sealed record SettingsReport(
    IReadOnlyList<string> ColourOverrides,
    ScreenSwitches Screens,
    bool DebugLog);
