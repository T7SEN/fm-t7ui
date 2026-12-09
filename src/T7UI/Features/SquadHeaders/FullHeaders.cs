// SPDX-License-Identifier: GPL-3.0-only
using HarmonyLib;

using T7UI.Core;
using T7UI.Core.Settings;
using T7UI.Core.Squad;
using T7UI.Features.SquadCells;
using T7UI.Guard;
using T7UI.Settings;

using Screen = T7UI.Core.Settings.Screen;

namespace T7UI.Features.SquadHeaders;

/// <summary>
/// Full column headers in the Squad and Tactics tables, part of squad-condition (REQ-SQUAD-05,
/// decision of 2026-11-27). The headers of the columns T7UI changes show the game's own full
/// column name, the translated text the game's column menu shows, so every game language works;
/// a narrow column cuts it with the game's own ellipsis. Display only: column widths, views and
/// saved views stay the game's (read only). Switch changes apply live both ways (REQ-SET-02).
/// When the fail-safe stops one of the headers' own tools or their frame step, the headers go
/// back to the game's text and stop for the session with one warning, while the squad-condition
/// cells go on.
/// The SquadTable and TacticsTable screen switches gate the headers per table kind and apply
/// live too (REQ-SET-04). Main thread only.
/// </summary>
internal static class FullHeaders
{
    /// <summary>The feature name of the full headers' General.DebugLog lines.</summary>
    internal const string DebugFeature = "squad-headers";

    private const string ApplyTool = "squad-headers-apply";
    private const string RestoreTool = "squad-headers-restore";
    private const string WalkTool = "squad-headers-walk";
    private const string ScreensTool = "squad-headers-screens";

    // Made once: a method group makes a new delegate on every use in C# 10.
    private static readonly Action OnBody = SwitchOn;
    private static readonly Action OffBody = SwitchOff;
    private static readonly Action RemoveBody = RemoveNow;
    private static readonly Action WalkBody = Walk;
    private static readonly Action ScreensBody = ApplyScreens;

    // Set when the open screens must be walked at the next frame step: after the install, the
    // patches cannot have seen a table that is already on screen.
    private static bool s_walkNeeded;

    // Set when the fail-safe asked for the removal inside a patched game method.
    private static bool s_removeRequested;

    // Set for the session once the fail-safe stopped one of the headers' own tools.
    private static bool s_stopped;

    // The screen switches as last applied, and the snapshot before them for the screens step.
    private static ScreenSwitches s_screens;
    private static ScreenSwitches s_screensBefore;

    // The settings version of the last debug counts line.
    private static int s_countsVersion = int.MinValue;

    /// <summary>True once Install succeeded.</summary>
    internal static bool IsReady { get; private set; }

    /// <summary>True while full names are shown: installed, switched on and not stopped by the fail-safe.</summary>
    internal static bool Active { get; private set; }

    /// <summary>
    /// True when the table kind's screen switch is on as the headers last applied it
    /// (REQ-SET-04); read once when a table is classified, never per header.
    /// </summary>
    internal static bool ScreenApplied(SquadTableKind kind)
    {
        return SquadTableScreens.IsOn(kind, s_screens);
    }

    /// <summary>
    /// Resolves the header anchors by name and installs the patches. Never throws. Returns null
    /// when ready, otherwise a short reason; the caller logs it once and squad-condition runs on
    /// without full headers (an optional place, as in P3).
    /// </summary>
    internal static string? Install(Harmony harmony)
    {
        if (IsReady)
        {
            return null;
        }

        try
        {
            string? reason = HeaderPatches.Install(harmony);
            if (reason is not null)
            {
                return LogText.OneLine(reason);
            }

            s_screens = T7UISettings.Screens;
            IsReady = true;
            Active = FeatureTable.IsOn(FeatureTable.SquadCondition);
            s_walkNeeded = Active;
            Plugin.L.LogInfo(SquadHeaderLines.Installed());
            return null;
        }
        catch (Exception ex)
        {
            if (T7UISettings.DebugLogOn)
            {
                Plugin.L.LogInfo(DebugLines.InstallDetail(DebugFeature, ex.ToString()));
            }

            return LogText.OneLine(ex.GetType().Name + ": " + ex.Message);
        }
    }

    /// <summary>
    /// Main thread, every frame, inside SafeHook.RunTool: applies squad-condition switch changes
    /// to live headers. Otherwise it compares one switch and, only while headers or tables wait,
    /// does that waiting work; with nothing waiting it allocates nothing.
    /// </summary>
    internal static void Tick()
    {
        if (!IsReady || s_stopped)
        {
            return;
        }

        if (T7UISettings.DebugLogOn && s_countsVersion != T7UISettings.Version)
        {
            s_countsVersion = T7UISettings.Version;
            LogCounts();
        }

        SquadPanels.ReleaseOld();
        if (s_removeRequested)
        {
            s_removeRequested = false;
            RunTool(RestoreTool, RemoveBody);
            return;
        }

        bool on = FeatureTable.IsOn(FeatureTable.SquadCondition);

        // A SquadTable or TacticsTable change while the headers stay on restores or walks that
        // kind's tables; with the feature switching, the switch below walks or restores every table
        // with the new screens. Any other screen (the player profile, say) only updates the snapshot,
        // so the waiting headers below still get their walk this frame.
        ScreenSwitches screens = T7UISettings.Screens;
        if (screens != s_screens)
        {
            bool kindChanged = AnyKindChanged(screens, s_screens);
            s_screensBefore = s_screens;
            s_screens = screens;
            if (kindChanged && Active && on)
            {
                RunTool(ScreensTool, ScreensBody);
                return;
            }
        }

        if (on != Active)
        {
            RunTool(on ? ApplyTool : RestoreTool, on ? OnBody : OffBody);
            return;
        }

        if (Active && (s_walkNeeded || HeaderBook.HasWork))
        {
            RunTool(WalkTool, WalkBody);
        }
    }

    /// <summary>
    /// Puts the game's own headers back after the fail-safe switched squad-condition off. Never
    /// throws. Inside a patched game method the work waits for the next frame step.
    /// </summary>
    internal static void Remove()
    {
        try
        {
            if (!IsReady || s_stopped)
            {
                return;
            }

            Active = false;
            s_walkNeeded = false;
            if (SafeHook.InGameMethod)
            {
                s_removeRequested = true;
                return;
            }

            s_removeRequested = false;
            RunTool(RestoreTool, RemoveBody);
        }
        catch (Exception)
        {
            // The feature is already off; a failed removal must not reach game code.
        }
    }

    // A header tool in the fail-safe. When the fail-safe has just stopped it, the headers stop
    // for the session: the patches return at once, the game's texts go back where they can, and
    // one warning says so. Frame step only.
    private static void RunTool(string tool, Action body)
    {
        if (SafeHook.RunTool(tool, body) || !SafeHook.IsDisabled(tool) || s_stopped)
        {
            return;
        }

        StopForSession(tool);
    }

    /// <summary>
    /// Frame step only: the headers' own frame step stopped for the session. The headers go back
    /// to the game's text and stop with one warning, as when one of their tools stops, so no
    /// later bind writes a full name that no switch could take back.
    /// </summary>
    internal static void Stop(string tool)
    {
        if (s_stopped)
        {
            return;
        }

        StopForSession(tool);
    }

    private static void StopForSession(string tool)
    {
        s_stopped = true;
        Active = false;
        s_walkNeeded = false;
        s_removeRequested = false;
        int restored = 0;
        int failed;
        try
        {
            restored = HeaderBook.RestoreAndClear();
            failed = HeaderBook.Failed;
        }
        catch (Exception)
        {
            failed = 1;
        }

        Plugin.L.LogWarning(SquadHeaderLines.Stopped(tool, restored, failed));
    }

    // One bounded walk finds the squad and tactics tables on screen now; the rest get their full
    // names when the game binds their headers.
    private static void SwitchOn()
    {
        Active = true;
        s_walkNeeded = false;
        HeaderBook.ForgetNames();
        HeaderPanels.Walk(out int tables, out int headers);
        Plugin.L.LogInfo(SquadHeaderLines.SwitchedOn(headers, tables, HeaderPanels.Failed + HeaderBook.Failed));
    }

    private static void SwitchOff()
    {
        Active = false;
        s_walkNeeded = false;
        int headers = HeaderBook.RestoreAndClear();
        Plugin.L.LogInfo(SquadHeaderLines.SwitchedOff(headers, HeaderBook.Failed));
    }

    private static void RemoveNow()
    {
        int headers = HeaderBook.RestoreAndClear();
        Plugin.L.LogInfo(SquadHeaderLines.Removed(headers, HeaderBook.Failed));
    }

    // True when the screen of a squad table kind differs between the two snapshots. Two kinds,
    // so a few integer operations, and only in a frame where some screen changed.
    private static bool AnyKindChanged(ScreenSwitches now, ScreenSwitches before)
    {
        IReadOnlyList<SquadTableKind> kinds = SquadTableScreens.TableKinds;
        for (int i = 0; i < kinds.Count; i++)
        {
            if (SquadTableScreens.Changed(kinds[i], now, before))
            {
                return true;
            }
        }

        return false;
    }

    // A live screen switch: a kind switched off gets the game's headers back and is no longer
    // tracked; a kind switched on is found by one walk of the open screens. One line per screen.
    private static void ApplyScreens()
    {
        bool anyOn = false;
        IReadOnlyList<SquadTableKind> kinds = SquadTableScreens.TableKinds;
        for (int i = 0; i < kinds.Count; i++)
        {
            SquadTableKind kind = kinds[i];
            if (!SquadTableScreens.Changed(kind, s_screens, s_screensBefore) || !SquadTableScreens.TryScreenOf(kind, out Screen screen))
            {
                continue;
            }

            if (s_screens.IsOn(screen))
            {
                anyOn = true;
                continue;
            }

            int restored = HeaderBook.RestoreKind(kind);
            Plugin.L.LogInfo(SquadScreenLines.HeadersOff(FeatureTable.SquadCondition, screen, restored, HeaderBook.Failed));
        }

        if (!anyOn)
        {
            return;
        }

        HeaderPanels.Walk(out _, out _);
        int failed = HeaderPanels.Failed + HeaderBook.Failed;
        for (int i = 0; i < kinds.Count; i++)
        {
            SquadTableKind kind = kinds[i];
            if (SquadTableScreens.Changed(kind, s_screens, s_screensBefore) && SquadTableScreens.TryScreenOf(kind, out Screen screen) && s_screens.IsOn(screen))
            {
                Plugin.L.LogInfo(SquadScreenLines.HeadersOn(FeatureTable.SquadCondition, screen, HeaderBook.ShownCount(kind), failed));
            }
        }
    }

    // General.DebugLog: the running counters, once per settings check while it is on.
    private static void LogCounts()
    {
        Plugin.L.LogInfo(DebugLines.Counts(
            DebugFeature,
            ("tables", HeaderBook.TableCount),
            ("other tables", HeaderBook.OtherCount),
            ("headers", HeaderBook.HeaderCount),
            ("pending", HeaderBook.PendingCount),
            ("last walk failed", HeaderBook.Failed)));
    }

    private static void Walk()
    {
        if (s_walkNeeded)
        {
            s_walkNeeded = false;
            HeaderPanels.Walk(out int tables, out int headers);
            Plugin.L.LogInfo(SquadHeaderLines.FirstWalk(headers, tables, HeaderPanels.Failed + HeaderBook.Failed));
        }

        HeaderBook.WalkQueued();
        HeaderBook.RetryPending();
    }
}
