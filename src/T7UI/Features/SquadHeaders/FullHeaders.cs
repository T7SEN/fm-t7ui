// SPDX-License-Identifier: GPL-3.0-only
using HarmonyLib;

using T7UI.Core;
using T7UI.Core.Squad;
using T7UI.Features.SquadCells;
using T7UI.Guard;

namespace T7UI.Features.SquadHeaders;

/// <summary>
/// Full column headers in the Squad and Tactics tables, part of squad-condition (REQ-SQUAD-05,
/// decision of 2026-11-27). The headers of the columns T7UI changes show the game's own full
/// column name, the translated text the game's column menu shows, so every game language works;
/// a narrow column cuts it with the game's own ellipsis. Display only: column widths, views and
/// saved views stay the game's (pillar 2). Switch changes apply live both ways (REQ-SET-02).
/// When the fail-safe stops one of the headers' own tools, the headers go back to the game's
/// text and stop for the session with one warning, while the squad-condition cells go on.
/// Main thread only.
/// </summary>
internal static class FullHeaders
{
    private const string ApplyTool = "squad-headers-apply";
    private const string RestoreTool = "squad-headers-restore";
    private const string WalkTool = "squad-headers-walk";

    // Made once: a method group makes a new delegate on every use in C# 10.
    private static readonly Action OnBody = SwitchOn;
    private static readonly Action OffBody = SwitchOff;
    private static readonly Action RemoveBody = RemoveNow;
    private static readonly Action WalkBody = Walk;

    // Set when the open screens must be walked at the next frame step: after the install, the
    // patches cannot have seen a table that is already on screen.
    private static bool s_walkNeeded;

    // Set when the fail-safe asked for the removal inside a patched game method.
    private static bool s_removeRequested;

    // Set for the session once the fail-safe stopped one of the headers' own tools.
    private static bool s_stopped;

    /// <summary>True once Install succeeded.</summary>
    internal static bool IsReady { get; private set; }

    /// <summary>True while full names are shown: installed, switched on and not stopped by the fail-safe.</summary>
    internal static bool Active { get; private set; }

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

            IsReady = true;
            Active = FeatureTable.IsOn(FeatureTable.SquadCondition);
            s_walkNeeded = Active;
            Plugin.L.LogInfo(SquadHeaderLines.Installed());
            return null;
        }
        catch (Exception ex)
        {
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

        SquadPanels.ReleaseOld();
        if (s_removeRequested)
        {
            s_removeRequested = false;
            RunTool(RestoreTool, RemoveBody);
            return;
        }

        bool on = FeatureTable.IsOn(FeatureTable.SquadCondition);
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
