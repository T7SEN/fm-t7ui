// SPDX-License-Identifier: GPL-3.0-only
using HarmonyLib;

using T7UI.Core;
using T7UI.Core.MergedTechnicals;
using T7UI.Guard;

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
/// switching off or the fail-safe gives the game's two lists back exactly. Main thread only.
/// </summary>
internal static class MergedEngine
{
    private const string QueueTool = "merged-technicals-queue";
    private const string WalkTool = "merged-technicals-walk";
    private const string RestoreTool = "merged-technicals-restore";

    // Made once: a method group makes a new delegate on every use in C# 10.
    private static readonly Action QueueBody = MergedPairs.ProcessQueue;
    private static readonly Action WalkBody = WalkPanels;
    private static readonly Action SwitchOffBody = static () => RestoreAll(removed: false);
    private static readonly Action RemoveBody = static () => RestoreAll(removed: true);

    private static bool s_walkNeeded;
    private static bool s_removeRequested;
    private static bool s_notFoundLogged;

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
            Applied = FeatureTable.IsOn(FeatureTable.MergedTechnicals);
            s_walkNeeded = Applied;
            IsReady = true;
            return null;
        }
        catch (Exception ex)
        {
            return LogText.OneLine(ex.GetType().Name + ": " + ex.Message);
        }
    }

    /// <summary>
    /// Main thread, every frame, inside SafeHook.RunTool. Applies a removal the fail-safe asked
    /// for inside a game method, applies switch changes live, finds the lists already on screen
    /// after the install or a switch-on, pairs queued lists and steps every pair. With nothing on
    /// screen it compares one switch and two counts.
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

        bool on = FeatureTable.IsOn(FeatureTable.MergedTechnicals);
        if (on != Applied)
        {
            Applied = on;
            if (on)
            {
                s_walkNeeded = true;
            }
            else
            {
                _ = MergedTools.Run(RestoreTool, SwitchOffBody);
            }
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

        if (!s_notFoundLogged && MergedPairs.NotFound > 0)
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

    // The open screens, once: every Technical list on screen is queued and paired in this frame step.
    private static void WalkPanels()
    {
        int queued = MergedPanels.QueueOpenLists();
        Plugin.L.LogInfo(MergedLines.OpenScreens(queued, MergedPanels.Failed));
    }
}
