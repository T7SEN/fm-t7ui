// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core.Health;
using T7UI.Dev;
using T7UI.Guard;
using T7UI.Settings;

namespace T7UI.Features;

/// <summary>
/// The features in this build, their switches and their health (coding patterns section 2,
/// REQ-SET-03, REQ-HEALTH-01). A feature joins the table in the phase that builds it. P2 has
/// the health badge and, while their Dev switches are on, the three M0 proofs (decision D-021).
/// The table is changed on the main thread only; the health book itself is thread-safe.
/// </summary>
internal static class FeatureTable
{
    /// <summary>The health badge and panel.</summary>
    internal const string Badge = FeatureCatalogue.Badge;

    /// <summary>M0 proof A, staff profile numbers (Dev).</summary>
    internal const string ProofStaffProfile = "proof-staff-profile";

    /// <summary>M0 proof B, staff table numbers (Dev).</summary>
    internal const string ProofStaffTable = "proof-staff-table";

    /// <summary>M0 proof C, jadedness log lines (Dev).</summary>
    internal const string ProofJadedness = "proof-jadedness";

    private static readonly List<string> Order = new();
    private static readonly Dictionary<string, Func<bool>> Switches = new(StringComparer.Ordinal);
    private static readonly Dictionary<string, Action> Removers = new(StringComparer.Ordinal);

    /// <summary>The one health state the badge, panel and self-check report read.</summary>
    internal static HealthBook Health { get; } = new();

    /// <summary>Main thread, once, after the settings are bound.</summary>
    internal static void RegisterAll()
    {
        // The badge is listed but not counted on itself, so a real failure of everything else shows red (D-027).
        Add(new FeatureInfo(Badge, "Health badge", IsDev: false, CountsOnBadge: false), static () => T7UISettings.IsSwitchOn("HealthBadge"));
        Add(new FeatureInfo(ProofStaffProfile, "Staff profile proof", IsDev: true), static () => DevSettings.ProofStaffProfile.Value);
        Add(new FeatureInfo(ProofStaffTable, "Staff table proof", IsDev: true), static () => DevSettings.ProofStaffTable.Value);
        Add(new FeatureInfo(ProofJadedness, "Jadedness proof", IsDev: true), static () => DevSettings.ProofJadedness.Value);
        ApplySettings();
    }

    /// <summary>
    /// True when the settings switch the feature on: General.Enabled and its own switch. Says
    /// nothing about the fail-safe; see <see cref="IsOn"/>.
    /// </summary>
    internal static bool IsSwitchedOn(string id)
    {
        return T7UISettings.Enabled.Value && Switches.TryGetValue(id, out Func<bool>? isOn) && isOn();
    }

    /// <summary>True when the feature is switched on and the fail-safe has not switched it off.</summary>
    internal static bool IsOn(string id)
    {
        return IsSwitchedOn(id) && !SafeHook.IsDisabled(id);
    }

    /// <summary>Main thread, after the first bind and after every reload: switches and the Dev simulation.</summary>
    internal static void ApplySettings()
    {
        foreach (string id in Order)
        {
            _ = Health.SetSwitch(id, IsSwitchedOn(id));
        }

        Health.SimulateAllDisabled = DevSettings.SimulateAllDisabled.Value;
    }

    /// <summary>The action that takes the feature's changes back out when the fail-safe stops it.</summary>
    internal static void SetRemover(string id, Action remove)
    {
        Removers[id] = remove;
    }

    /// <summary>The feature applied successfully: it now shows OK (unless it is disabled or off).</summary>
    internal static void MarkOk(string id)
    {
        _ = Health.MarkOk(id);
    }

    /// <summary>
    /// A failed resolve: the feature is switched off for the session with a reason, one warning
    /// line and its changes removed (REQ-CORE-05).
    /// </summary>
    internal static void ResolveFailed(string id, string reason)
    {
        // Logged on the first failure even while the feature is switched off, so the reason the
        // panel shows later is always in the log too.
        bool first = SafeHook.Disable(id);
        _ = Health.Disable(id, reason);
        if (first)
        {
            Plugin.L.LogWarning($"T7UI {id} disabled: {reason}");
        }

        RunRemover(id);
    }

    /// <summary>Called by the fail-safe after it switched a feature off (REQ-CORE-04).</summary>
    internal static void GuardDisabled(string id, string reason)
    {
        _ = Health.Disable(id, reason);
        RunRemover(id);
    }

    private static void Add(FeatureInfo info, Func<bool> isSwitchedOn)
    {
        Order.Add(info.Id);
        Switches[info.Id] = isSwitchedOn;
        Health.Register(info, switchedOn: false);
    }

    private static void RunRemover(string id)
    {
        if (!Removers.TryGetValue(id, out Action? remove))
        {
            return;
        }

        try
        {
            remove();
        }
        catch (Exception)
        {
            // The feature is already off; a failed removal must not reach game code.
        }
    }
}
