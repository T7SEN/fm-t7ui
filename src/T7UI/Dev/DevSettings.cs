// SPDX-License-Identifier: GPL-3.0-only
using BepInEx.Configuration;

using T7UI.Settings;

namespace T7UI.Dev;

/// <summary>
/// The Dev section of t7sen.fm27.ui.cfg: diagnostics and the M0 proofs. Every switch is off and
/// the dump key is empty by default, so a normal install gets no key and no proof (REQ-SET-06).
/// </summary>
internal static class DevSettings
{
    private const string Section = "Dev";

    internal static ConfigEntry<string> DumpKey { get; private set; } = null!;

    internal static ConfigEntry<bool> ProofStaffProfile { get; private set; } = null!;

    internal static ConfigEntry<bool> ProofStaffTable { get; private set; } = null!;

    internal static ConfigEntry<bool> ProofJadedness { get; private set; } = null!;

    internal static ConfigEntry<bool> ThrowInHook { get; private set; } = null!;

    internal static ConfigEntry<bool> FrameTimer { get; private set; } = null!;

    internal static ConfigEntry<bool> SimulateAllDisabled { get; private set; } = null!;

    /// <summary>True once Bind has run; the guard reads ThrowInHook only after that.</summary>
    internal static bool IsBound { get; private set; }

    /// <summary>Proof A runs only while General.Enabled and its own switch are both on.</summary>
    internal static bool StaffProfileOn => T7UISettings.Enabled.Value && ProofStaffProfile.Value;

    /// <summary>Proof B runs only while General.Enabled and its own switch are both on.</summary>
    internal static bool StaffTableOn => T7UISettings.Enabled.Value && ProofStaffTable.Value;

    /// <summary>Proof C runs only while General.Enabled and its own switch are both on.</summary>
    internal static bool JadednessOn => T7UISettings.Enabled.Value && ProofJadedness.Value;

    internal static void Bind(ConfigFile config)
    {
        DumpKey = config.Bind(Section, "DumpKey", string.Empty,
            "For diagnostics only. The name of a keyboard key (for example F7) that writes the live UI tree to BepInEx\\T7UI\\dumps. Empty means no key.");
        ProofStaffProfile = config.Bind(Section, "ProofStaffProfile", false,
            "For diagnostics only. M0 proof: staff profile attributes as numbers.");
        ProofStaffTable = config.Bind(Section, "ProofStaffTable", false,
            "For diagnostics only. M0 proof: staff table attributes as numbers while scrolling.");
        ProofJadedness = config.Bind(Section, "ProofJadedness", false,
            "For diagnostics only. M0 proof: log each first-team player's jadedness when the squad screen opens.");
        ThrowInHook = config.Bind(Section, "ThrowInHook", false,
            "For diagnostics only. Makes every guarded hook throw a test error, to check that the fail-safe switches the feature off.");
        FrameTimer = config.Bind(Section, "FrameTimer", false,
            "For diagnostics only. Logs the average and worst frame time every 600 frames.");
        SimulateAllDisabled = config.Bind(Section, "SimulateAllDisabled", false,
            "For diagnostics only. Shows every switched-on feature as disabled on the badge, the panel and the report, to check the red badge. Changes nothing in the game.");
        IsBound = true;
    }
}
