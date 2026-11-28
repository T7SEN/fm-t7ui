// SPDX-License-Identifier: GPL-3.0-only
using HarmonyLib;

using T7UI.Core;
using T7UI.Core.MergedTechnicals;
using T7UI.Core.Settings;
using T7UI.Guard;
using T7UI.Settings;

using Screen = T7UI.Core.Settings.Screen;

namespace T7UI.Features.MergedTechnicals;

/// <summary>
/// The merged-technicals feature (feature 2; REQ-PLAYER-01 to REQ-PLAYER-03). Wherever the game
/// shows an outfield player's Technical and Set Pieces lists in one column (seen in game: the
/// player profile and the hover tooltip, Tactics included), the Technical list shows the game's items of both lists as one list ordered by the
/// displayed names in the game language's culture, and the Set Pieces heading, divider and list
/// are hidden. Data merge only: the game draws, binds and recycles every row; T7UI never moves
/// a row, never writes game data, files or saved views (REQ-CORE-07). The goalkeeper lists and
/// the recruitment carousel (Set Pieces in another column) stay as the game shows them by
/// construction. Switching on and off applies live, to lists already on screen too (REQ-SET-02);
/// switching off or the fail-safe gives the game's two lists back exactly. The screen switches
/// PlayerProfile and PlayerTooltip apply live too (REQ-SET-04): a screen switched off gives its
/// pairs back, a screen switched on walks the open screens once. Main thread only.
/// </summary>
internal static class MergedEngine
{
    private const string QueueTool = "merged-technicals-queue";
    private const string WalkTool = "merged-technicals-walk";
    private const string RestoreTool = "merged-technicals-restore";
    private const string ScreenTool = "merged-technicals-screens";

    // Made once: a method group makes a new delegate on every use in C# 10.
    private static readonly Action QueueBody = MergedPairs.ProcessQueue;
    private static readonly Action WalkBody = WalkPanels;
    private static readonly Action SwitchOffBody = static () => RestoreAll(removed: false);
    private static readonly Action RemoveBody = static () => RestoreAll(removed: true);
    private static readonly Action ScreensBody = ApplyScreens;
    private static readonly Action ForgetBody = Forget;

    private static bool s_walkNeeded;
    private static bool s_removeRequested;
    private static bool s_notFoundLogged;

    // The Screens snapshot last applied, and the change the screen tool works on (the tool takes no state).
    private static ScreenSwitches s_screens;
    private static ScreenSwitches s_screensBefore;
    private static ScreenSwitches s_screensNow;
    private static int s_countsVersion = int.MinValue;

    /// <summary>True once Install succeeded; every patch body returns at once before that.</summary>
    internal static bool IsReady { get; private set; }

    /// <summary>True while the feature is applied: switched on and not stopped, as of the last frame step.</summary>
    internal static bool Applied { get; private set; }

    /// <summary>The game's SetList calls counted since the last read (Dev.FrameTimer).</summary>
    internal static int TakeListBinds()
    {
        return MergedPatches.TakeListBinds();
    }

    /// <summary>
    /// Resolves every anchor by name and installs the patches. Never throws. Returns null when
    /// ready, otherwise a short reason; the caller then disables the feature with it (REQ-CORE-05).
    /// </summary>
    internal static string? Install(Harmony harmony)
    {
        if (IsReady)
        {
            return null;
        }

        try
        {
            // The styles and the culture first: a frame step must never meet them missing.
            MergedLists.Prepare();
            string? reason = MergedPatches.Install(harmony);
            if (reason is not null)
            {
                return LogText.OneLine(reason);
            }

            Plugin.L.LogInfo(MergedLines.Installed());
            MergedCulture.Start();
            s_screens = T7UISettings.Screens;
            Applied = FeatureTable.IsOn(FeatureTable.MergedTechnicals);
            s_walkNeeded = Applied;
            IsReady = true;
            return null;
        }
        catch (Exception ex)
        {
            if (T7UISettings.DebugLogOn)
            {
                Plugin.L.LogInfo(DebugLines.InstallDetail(FeatureTable.MergedTechnicals, ex.ToString()));
            }

            return LogText.OneLine(ex.GetType().Name + ": " + ex.Message);
        }
    }

    /// <summary>
    /// Main thread, every frame, inside SafeHook.RunTool. Applies a removal the fail-safe asked
    /// for inside a game method, applies switch changes live, finds the lists already on screen
    /// after the install or a switch-on, pairs queued lists and steps every pair. With nothing on
    /// screen it compares one switch, one screen snapshot and two counts.
    /// </summary>
    internal static void Tick()
    {
        if (!IsReady)
        {
            return;
        }

        if (MergedTools.HasPending)
        {
            MergedTools.ReportPending();
        }

        if (s_removeRequested)
        {
            s_removeRequested = false;
            Applied = false;
            _ = MergedTools.Run(RestoreTool, RemoveBody);
        }

        if (T7UISettings.DebugLogOn && s_countsVersion != T7UISettings.Version)
        {
            LogCounts();
        }

        bool on = FeatureTable.IsOn(FeatureTable.MergedTechnicals);
        ScreenSwitches screens = T7UISettings.Screens;
        bool screensChanged = screens.ChangedFor(FeatureTable.MergedTechnicals, s_screens);
        s_screensBefore = s_screens;
        s_screensNow = screens;
        s_screens = screens;
        if (on != Applied)
        {
            Applied = on;
            if (on && screensChanged && s_screensBefore.AllOffFor(FeatureTable.MergedTechnicals))
            {
                // Back on because a screen was switched on: the screen line reports the walk.
                _ = MergedTools.Run(ScreenTool, ScreensBody);
            }
            else if (on)
            {
                s_walkNeeded = true;
            }
            else if (screensChanged && screens.AllOffFor(FeatureTable.MergedTechnicals))
            {
                // Off because the last screen was switched off: one line per screen, then the rest is let go.
                _ = MergedTools.Run(ScreenTool, ScreensBody);
                _ = MergedTools.Run(RestoreTool, ForgetBody);
            }
            else
            {
                _ = MergedTools.Run(RestoreTool, SwitchOffBody);
            }
        }
        else if (on && screensChanged)
        {
            _ = MergedTools.Run(ScreenTool, ScreensBody);
        }

        if (!on)
        {
            return;
        }

        if (s_walkNeeded)
        {
            s_walkNeeded = false;
            _ = MergedTools.Run(WalkTool, WalkBody);
        }

        if (MergedPairs.QueueCount > 0)
        {
            _ = MergedTools.Run(QueueTool, QueueBody);
        }

        if (MergedPairs.Count > 0)
        {
            MergedPairs.StepAll(UnityEngine.Time.realtimeSinceStartup);
        }

        if (!s_notFoundLogged && MergedPairs.NotFound > 0 && T7UISettings.DebugLogOn)
        {
            s_notFoundLogged = true;
            Plugin.L.LogInfo(MergedLines.NotFound(MergedPairs.NotFound));
        }

        if (MergedTools.HasPending)
        {
            MergedTools.ReportPending();
        }
    }

    /// <summary>
    /// Takes the feature's changes back out after the fail-safe or a failed install switched it
    /// off. Never throws; inside a patched game method the work waits for the next frame step.
    /// </summary>
    internal static void Remove()
    {
        try
        {
            if (!IsReady)
            {
                return;
            }

            if (SafeHook.InGameMethod)
            {
                s_removeRequested = true;
                return;
            }

            Applied = false;
            _ = MergedTools.Run(RestoreTool, RemoveBody);
        }
        catch (Exception)
        {
            // The feature is already off; a failed removal must not reach game code.
        }
    }

    private static void RestoreAll(bool removed)
    {
        MergedPairs.RestoreAll(out int restored, out int failed);
        Plugin.L.LogInfo(removed ? MergedLines.Removed(restored, failed) : MergedLines.SwitchedOff(restored, failed));
    }

    // After the last screen went off and its pairs were given back: the queue and what was read
    // are let go silently, so nothing is left from the screens that are off.
    private static void Forget()
    {
        MergedPairs.RestoreAll(out _, out _);
    }

    // A live screen change (REQ-SET-04): each screen switched off gives its pairs back with one
    // line; if any screen was switched on, the open screens are walked once and each such
    // screen gets one line with the walk's count.
    private static void ApplyScreens()
    {
        IReadOnlyList<Screen> screens = ScreenCatalogue.ScreensFor(FeatureTable.MergedTechnicals);
        bool walk = false;
        for (int i = 0; i < screens.Count; i++)
        {
            Screen screen = screens[i];
            if (!s_screensNow.Changed(screen, s_screensBefore))
            {
                continue;
            }

            if (s_screensNow.IsOn(screen))
            {
                walk = true;
                continue;
            }

            MergedPairs.RestoreScreen(screen, out int restored, out int failed);
            Plugin.L.LogInfo(MergedLines.ScreenOff(screen, restored, failed));
        }

        if (!walk)
        {
            return;
        }

        s_walkNeeded = false;
        int queued = MergedPanels.QueueOpenLists();
        for (int i = 0; i < screens.Count; i++)
        {
            Screen screen = screens[i];
            if (s_screensNow.Changed(screen, s_screensBefore) && s_screensNow.IsOn(screen))
            {
                Plugin.L.LogInfo(MergedLines.ScreenOn(screen, queued, MergedPanels.Failed));
            }
        }
    }

    // General.DebugLog: one snapshot of the counters after each settings check (REQ-SET-05),
    // and the culture facts if they were made before DebugLog was switched on.
    private static void LogCounts()
    {
        s_countsVersion = T7UISettings.Version;
        MergedCulture.LogFactsOnce();
        Plugin.L.LogInfo(DebugLines.Counts(
            FeatureTable.MergedTechnicals,
            ("pairs", MergedPairs.Count),
            ("profile pairs", MergedPairs.CountOn(Screen.PlayerProfile)),
            ("tooltip pairs", MergedPairs.CountOn(Screen.PlayerTooltip)),
            ("queued", MergedPairs.QueueCount),
            ("not found", MergedPairs.NotFound),
            ("screen skips", MergedPairs.ScreenSkips),
            ("walk failed", MergedPanels.Failed)));
    }

    // The open screens, once: every Technical list on screen is queued and paired in this frame step.
    private static void WalkPanels()
    {
        int queued = MergedPanels.QueueOpenLists();
        Plugin.L.LogInfo(MergedLines.OpenScreens(queued, MergedPanels.Failed));
    }
}
