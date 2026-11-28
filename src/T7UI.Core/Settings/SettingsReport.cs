// SPDX-License-Identifier: GPL-3.0-only
namespace T7UI.Core.Settings;

/// <summary>
/// The settings the self-check report lists (REQ-HEALTH-01): the checked preset, the value
/// kinds with a colour override in use (scale names, for example "Attribute"), the screen
/// switches and whether General.DebugLog is on.
/// </summary>
public sealed record SettingsReport(
    Preset Preset,
    IReadOnlyList<string> ColourOverrides,
    ScreenSwitches Screens,
    bool DebugLog);
