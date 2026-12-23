// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core;
using T7UI.Core.Health;
using T7UI.Dev;
using T7UI.Guard;
using T7UI.Settings;

namespace T7UI.Features;

/// <summary>
/// The features in this build, their switches and their health (REQ-SET-03,
/// REQ-HEALTH-01). A feature joins the table in the phase that builds it: the
/// health badge in P2, squad condition and jadedness in P4 (the M0 jadedness proof it replaces
/// is removed), merged technicals and match tiles in P5. The staff numbers and staff search
/// numbers of P3 were removed in 1.0.0-beta.2, because FM27 27.2.0 shows staff numbers itself
/// (decision D-076). Team fixtures joined in December 2026. From P6 a feature whose screens are
/// all off counts as switched off. The table is changed on the main thread only; the health book
/// itself is thread-safe.
/// </summary>
internal static class FeatureTable
{
    /// <summary>The health badge and panel.</summary>
    internal const string Badge = FeatureCatalogue.Badge;

    /// <summary>Feature 3: Condition and Match Sharpness as coloured %, the injury icon, the Morale word and full headers (REQ-SQUAD-01 to REQ-SQUAD-05).</summary>
    internal const string SquadCondition = "squad-condition";

    /// <summary>Feature 9: jadedness as a number in the game's Fatigue column (REQ-SQUAD-06).</summary>
    internal const string Jadedness = "jadedness";

    /// <summary>Feature 2: Technical and Set Pieces as one alphabetical list for outfield players (REQ-PLAYER-01 to REQ-PLAYER-03).</summary>
    internal const string MergedTechnicals = "merged-technicals";

    /// <summary>Feature 4: the live match screen's squad bar, coloured Condition % in place of the condition icon (REQ-MATCH-01).</summary>
    internal const string MatchTiles = "match-tiles";

    /// <summary>Team fixtures: the next match of the club's reserve and youth teams in a box in the top bar (REQ-FIX-01 to REQ-FIX-05).</summary>
    internal const string TeamFixtures = "team-fixtures";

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
        AddUserFeature(SquadCondition);
        AddUserFeature(Jadedness);
        AddUserFeature(MergedTechnicals);
        AddUserFeature(MatchTiles);
        AddUserFeature(TeamFixtures);
        ApplySettings();
    }

    /// <summary>
    /// True when the settings switch the feature on: General.Enabled, its own switch and, for a
    /// user feature, at least one of its screens (REQ-SET-04). Says nothing about the fail-safe;
    /// see <see cref="IsOn"/>.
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
            LogHealthIfChanged(id, Health.SetSwitch(id, IsSwitchedOn(id)));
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
        LogHealthIfChanged(id, Health.MarkOk(id));
    }

    /// <summary>
    /// The feature stopped showing anything complete: it reads "not checked yet" again until the
    /// next MarkOk.
    /// </summary>
    internal static void MarkUnproven(string id)
    {
        LogHealthIfChanged(id, Health.ClearOk(id));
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
        bool changed = Health.Disable(id, reason);
        if (first)
        {
            Plugin.L.LogWarning($"T7UI {id} disabled: {reason}");
        }

        LogHealthIfChanged(id, changed);
        RunRemover(id);
    }

    /// <summary>Called by the fail-safe after it switched a feature off (REQ-CORE-04).</summary>
    internal static void GuardDisabled(string id, string reason)
    {
        LogHealthIfChanged(id, Health.Disable(id, reason));
        RunRemover(id);
    }

    // A user feature takes its name and Features switch key from the catalogue (decision D-020).
    private static void AddUserFeature(string id)
    {
        CatalogueEntry entry = FeatureCatalogue.Find(id)
            ?? throw new InvalidOperationException("feature " + id + " is not in the catalogue");
        string switchKey = entry.SwitchKey;
        string featureId = entry.Id;

        // A feature whose screens are all off counts as switched off (REQ-SET-04): health shows
        // "off" and the badge stops counting it. General.Enabled and the Features switch still win.
        Add(new FeatureInfo(entry.Id, entry.Name, IsDev: false), () => T7UISettings.IsSwitchOn(switchKey) && !T7UISettings.Screens.AllOffFor(featureId));
    }

    private static void Add(FeatureInfo info, Func<bool> isSwitchedOn)
    {
        Order.Add(info.Id);
        Switches[info.Id] = isSwitchedOn;
        Health.Register(info, switchedOn: false);
    }

    // General.DebugLog: one line per real change of a feature's shown health.
    private static void LogHealthIfChanged(string id, bool changed)
    {
        if (!changed || !T7UISettings.DebugLogOn)
        {
            return;
        }

        FeatureHealth? health = Health.Get(id);
        if (health is not null)
        {
            Plugin.L.LogInfo(DebugLines.HealthChanged(id, HealthText.KindWord(health.Kind), health.Reason));
        }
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
