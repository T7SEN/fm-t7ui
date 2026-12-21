// SPDX-License-Identifier: GPL-3.0-only
using BepInEx.Configuration;

using T7UI.Core.Health;

namespace T7UI.Dev;

/// <summary>
/// The Dev section of t7sen.fm27.ui.cfg: diagnostics only. Every switch is off and the dump key
/// and the dry-run list are empty by default, so a normal install gets no key and no simulated
/// failure (REQ-SET-06). The M0 proofs were replaced by the staff features in P3 (removed in
/// 1.0.0-beta.2, decision D-076) and the jadedness feature in P4.
/// </summary>
internal static class DevSettings
{
    private const string Section = "Dev";

    internal static ConfigEntry<string> DumpKey { get; private set; } = null!;

    internal static ConfigEntry<bool> ThrowInHook { get; private set; } = null!;

    internal static ConfigEntry<bool> FrameTimer { get; private set; } = null!;

    internal static ConfigEntry<bool> SimulateAllDisabled { get; private set; } = null!;

    internal static ConfigEntry<string> SimulateMissingAnchors { get; private set; } = null!;

    /// <summary>
    /// The features Dev.SimulateMissingAnchors lists, read once in Bind: the feature host and the
    /// self-check report use this copy, so a change in the file applies at the next start.
    /// </summary>
    internal static SimulatedAnchors MissingAnchors { get; private set; } = SimulatedAnchors.None;

    /// <summary>True once Bind has run; the guard reads ThrowInHook only after that.</summary>
    internal static bool IsBound { get; private set; }

    internal static void Bind(ConfigFile config)
    {
        DumpKey = config.Bind(Section, "DumpKey", string.Empty,
            "For diagnostics only. The name of a keyboard key (for example F7) that writes the live UI tree to BepInEx\\T7UI\\dumps. Empty means no key.");
        ThrowInHook = config.Bind(Section, "ThrowInHook", false,
            "For diagnostics only. Makes every guarded hook throw a test error, to check that the fail-safe switches the feature off.");
        FrameTimer = config.Bind(Section, "FrameTimer", false,
            "For diagnostics only. Logs the average and worst frame time every 600 frames.");
        SimulateAllDisabled = config.Bind(Section, "SimulateAllDisabled", false,
            "For diagnostics only. Shows every switched-on feature as disabled on the badge, the panel and the report, to check the red badge. Changes nothing in the game.");
        SimulateMissingAnchors = config.Bind(Section, "SimulateMissingAnchors", string.Empty,
            "For diagnostics only, a patch-day dry run: the features listed here, separated by commas, switch themselves off with a simulated reason as after a game patch (valid ids: squad-condition, jadedness, merged-technicals, match-tiles, team-fixtures). A change applies at the next start; empty means none.");
        IsBound = true;
        ReadMissingAnchors();
    }

    // Read once; a name that is no user feature gets one warning and is left out.
    private static void ReadMissingAnchors()
    {
        MissingAnchors = SimulatedAnchors.Parse(SimulateMissingAnchors.Value);
        string? unknown = MissingAnchors.UnknownLine();
        if (unknown is not null)
        {
            Plugin.L.LogWarning(unknown);
        }
    }
}
