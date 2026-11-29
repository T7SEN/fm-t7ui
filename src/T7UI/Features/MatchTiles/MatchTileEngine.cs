// SPDX-License-Identifier: GPL-3.0-only
using HarmonyLib;

using T7UI.Core;
using T7UI.Core.MatchTiles;
using T7UI.Core.Settings;
using T7UI.Guard;
using T7UI.Settings;

using UnityEngine.UIElements;

using Screen = T7UI.Core.Settings.Screen;

namespace T7UI.Features.MatchTiles;

/// <summary>
/// The match-tiles feature (feature 4, REQ-MATCH-01): the squad bar at the bottom of the live
/// match screen. In the expanded bar (starters and the subs view) and the collapsed bar alike, the
/// coloured Condition % takes the condition icon's place and nothing else in the tile moves
/// (D-056). An injured player keeps the game's injury icon and no number. T7UI adds one of the
/// game's own SIText elements per tile right after the condition switch, bound to the same value
/// the condition icon binds, and hides the icon with inline styles only; the game binds and
/// recycles the text with its tile. The in-match
/// Tactics table stays as the game shows it (D-046). Read-only: the live visual tree only, never
/// game data, files or saved views (REQ-CORE-07). Switch, screen (Screens.MatchScreen, REQ-SET-04)
/// and colour changes apply live with one bounded walk per change (REQ-SET-02). Its own engine
/// and fail-safe (D-043). Main thread only.
/// </summary>
internal static class MatchTileEngine
{
    private const string OnTool = "match-tiles-on";
    private const string OffTool = "match-tiles-off";
    private const string ColoursTool = "match-tiles-colours";
    private const string LeftTool = "match-tiles-left";
    private const string WalkTool = "match-tiles-walk";
    private const string PendingTool = "match-tiles-pending";
    private const string BindTool = "match-tiles-bind";
    private const string RecheckTool = "match-tiles-recheck";
    private const string ScreenTool = "match-tiles-screen-check";
    private const string SoonTool = "match-tiles-soon-check";
    private const string PruneTool = "match-tiles-row-check";
    private const string FactsTool = "match-tiles-facts";

    // Frames after the first expanded number shows before its tile's size is read, so the layout has run.
    private const int SizeDelayFrames = 30;

    // Made once: a method group makes a new delegate on every use in C# 10.
    private static readonly Action OnBody = TurnOn;
    private static readonly Action OffBody = TurnOff;
    private static readonly Action ColoursBody = RefreshColours;
    private static readonly Action LeftBody = MatchTileLists.ProcessLeft;
    private static readonly Action WalkBody = MatchTileLists.WalkQueued;
    private static readonly Action PendingBody = MatchTileLists.InsertPending;
    private static readonly Action BindBody = MatchTileLists.BindQueued;
    private static readonly Action RecheckBody = MatchTileLists.Recheck;
    private static readonly Action ScreenBody = MatchTileLists.CheckOnScreen;
    private static readonly Action SoonBody = MatchTileLists.RecheckSoon;
    private static readonly Action PruneBody = MatchTileLists.PruneLetGo;
    private static readonly Action FactsBody = LogFacts;

    private static readonly bool[] FirstShown = new bool[(int)MatchTileKind.Collapsed + 1];

    private static bool s_removeRequested;
    private static int s_frame;
    private static ScreenSwitches s_screens;
    private static bool s_screenChange;
    private static int s_countsVersion = int.MinValue;
    private static MatchTileLink? s_sizeLink;
    private static int s_sizeFrame;
    private static bool s_sizeLogged;

    /// <summary>True once Install succeeded; every patch body returns at once before that.</summary>
    internal static bool IsReady { get; private set; }

    /// <summary>True while T7UI's texts are in the tiles: the feature is on and was applied.</summary>
    internal static bool IsApplied { get; private set; }

    /// <summary>Every text T7UI added, for the game callbacks' single lookup.</summary>
    internal static MatchTileBook Book { get; } = new(MatchTileRules.ListLimit, MatchTileRules.TextsPerList);

    /// <summary>The value callback calls counted since the last read, then starts again from 0 (Dev.FrameTimer).</summary>
    internal static int TakeValueCalls()
    {
        return MatchTilePatches.TakeValueCalls();
    }

    /// <summary>
    /// Resolves every anchor by name and installs the patches. Never throws. Returns null when
    /// ready, otherwise a short reason; the caller then disables match-tiles with it (REQ-CORE-05).
    /// The first frame step after it walks the open screens, so a match already on screen changes.
    /// </summary>
    internal static string? Install(Harmony harmony)
    {
        if (IsReady)
        {
            return null;
        }

        try
        {
            // The icon reads, styles and colours first: a patch must never meet them missing.
            string? reason = MatchTileIconPath.Resolve();
            if (reason is not null)
            {
                return LogText.OneLine(reason);
            }

            MatchTileStyles.Prepare();
            _ = MatchTileColours.Refresh();
            reason = MatchTilePatches.Install(harmony);
            if (reason is not null)
            {
                return LogText.OneLine(reason);
            }

            s_screens = T7UISettings.Screens;
            IsReady = true;
            Plugin.L.LogInfo(MatchTileLines.Installed(MatchTilePatches.PatchedList));
            return null;
        }
        catch (Exception ex)
        {
            if (T7UISettings.DebugLogOn)
            {
                Plugin.L.LogInfo(DebugLines.InstallDetail(FeatureTable.MatchTiles, ex.ToString()));
            }

            return LogText.OneLine(ex.GetType().Name + ": " + ex.Message);
        }
    }

    /// <summary>
    /// Main thread, every frame, inside SafeHook.RunTool. Applies a switch change live (one walk
    /// of the open screens on, every text out off), then, while on, takes out the texts of lists
    /// that left the screen, walks lists that came back, gives waiting tiles their text, binds new
    /// texts and every half second lets each tile decide again; otherwise it only compares the
    /// feature and screen switches and a few counts.
    /// </summary>
    internal static void Tick()
    {
        if (!IsReady)
        {
            return;
        }

        s_frame++;
        MatchTileLists.Frame = s_frame;
        if (MatchTileTools.HasPending)
        {
            MatchTileTools.ReportPending();
        }

        if (T7UISettings.DebugLogOn && s_countsVersion != T7UISettings.Version)
        {
            LogCounts();
        }

        bool on = FeatureTable.IsOn(FeatureTable.MatchTiles) && T7UISettings.ScreenOn(Screen.MatchScreen);
        ScreenSwitches screens = T7UISettings.Screens;
        bool screenChanged = screens.Changed(Screen.MatchScreen, s_screens);
        s_screens = screens;
        if (s_removeRequested)
        {
            s_removeRequested = false;
            if (IsApplied)
            {
                _ = MatchTileTools.Run(OffTool, OffBody);
            }
        }

        if (on != IsApplied)
        {
            // The live switch line names the screen when its switch is what changed.
            s_screenChange = screenChanged;
            _ = MatchTileTools.Run(on ? OnTool : OffTool, on ? OnBody : OffBody);
            s_screenChange = false;
        }

        if (!IsApplied)
        {
            return;
        }

        Step();
        if (MatchTileTools.HasPending)
        {
            MatchTileTools.ReportPending();
        }
    }

    /// <summary>
    /// Takes the feature's changes back out after the fail-safe switched it off. Never throws;
    /// inside a patched game method the work waits for the next frame step.
    /// </summary>
    internal static void Remove()
    {
        try
        {
            if (!IsReady || !IsApplied)
            {
                return;
            }

            if (SafeHook.InGameMethod)
            {
                s_removeRequested = true;
                return;
            }

            _ = MatchTileTools.Run(OffTool, OffBody);
        }
        catch (Exception)
        {
            // The feature is already off; a failed removal must not reach game code.
        }
    }

    /// <summary>A number showed in a tile: the first of each kind is logged, and the first expanded tile's size is read a little later.</summary>
    internal static void NoteShown(MatchTileLink link)
    {
        int kind = (int)link.Kind;
        if (FirstShown[kind])
        {
            return;
        }

        FirstShown[kind] = true;
        Plugin.L.LogInfo(MatchTileLines.FirstTile(link.Kind, link.ListKind));
        if (link.Kind == MatchTileKind.Expanded && !s_sizeLogged)
        {
            s_sizeLink = link;
            s_sizeFrame = s_frame;
        }
    }

    private static void Step()
    {
        if (!MatchTileColours.IsCurrent)
        {
            _ = MatchTileTools.Run(ColoursTool, ColoursBody);
        }

        if (MatchTileLists.HasLeft)
        {
            _ = MatchTileTools.Run(LeftTool, LeftBody);
        }

        if (MatchTileLists.HasWalkQueue)
        {
            _ = MatchTileTools.Run(WalkTool, WalkBody);
        }

        if (MatchTileLists.HasPending)
        {
            _ = MatchTileTools.Run(PendingTool, PendingBody);
        }

        if (MatchTileLists.HasBindQueue)
        {
            _ = MatchTileTools.Run(BindTool, BindBody);
        }

        // Tiles a value or a bind just reached look again at the next frame steps, as the
        // switch's resolved styles can lag a frame; every tile also looks every RecheckFrames.
        if (MatchTileLists.HasSoon)
        {
            _ = MatchTileTools.Run(SoonTool, SoonBody);
        }

        if (MatchTileLists.LinkCount > 0 && MatchTileRules.IsDue(s_frame, MatchTileRules.RecheckFrames))
        {
            _ = MatchTileTools.Run(RecheckTool, RecheckBody);
        }

        // A list that left the screen is also found by checking its panel, whatever the detach
        // events did, so a match screen taken down without one is still let go (REQ-CORE-08).
        if (MatchTileLists.ListCount > 0 && MatchTileRules.IsDue(s_frame, MatchTileRules.ValidityFrames))
        {
            _ = MatchTileTools.Run(ScreenTool, ScreenBody);
        }

        // Rows a list stops showing while it stays on screen give their texts back on the same period.
        if (MatchTileLists.LinkCount > 0 && MatchTileRules.IsDue(s_frame, MatchTileRules.ValidityFrames))
        {
            _ = MatchTileTools.Run(PruneTool, PruneBody);
        }

        _ = MatchTileTools.Run(FactsTool, FactsBody);
    }

    // A live switch-on (the first follows the install): one walk of the open screens, so a match
    // already on screen changes at once (REQ-SET-02).
    private static void TurnOn()
    {
        IsApplied = true;
        MatchTileGuard.ResetOk();
        MatchTileLists.ResetCounts();
        IReadOnlyList<MatchListState> lists = MatchTilePanels.FindLists();
        int count = lists.Count;
        for (int i = 0; i < count; i++)
        {
            MatchTileLists.WalkGuarded(lists[i]);
        }

        MatchTilePanels.Release();
        int failed = MatchTileLists.Failed + MatchTilePanels.Failed;
        Plugin.L.LogInfo(s_screenChange
            ? MatchTileLines.ScreenOn(Screen.MatchScreen, count, MatchTileLists.Visits, MatchTileLists.Added, MatchTileLists.Bound, failed)
            : MatchTileLines.SwitchedOn(count, MatchTileLists.Visits, MatchTileLists.Added, MatchTileLists.Bound, failed));
        MatchTileLists.ReportLeft();
    }

    // A live switch-off or a fail-safe stop: every text out, every tile back to the game's look,
    // every element let go (REQ-CORE-08).
    private static void TurnOff()
    {
        IsApplied = false;
        s_sizeLink = null;
        MatchTileLists.ResetCounts();
        MatchTileLists.ReportLeft();
        int removed = MatchTileLists.RemoveAll();
        Plugin.L.LogInfo(s_screenChange
            ? MatchTileLines.ScreenOff(Screen.MatchScreen, removed, MatchTileLists.Failed)
            : MatchTileLines.SwitchedOff(removed, MatchTileLists.Failed));
    }

    // A settings check: the colours are worked out again; only when a band changed does every
    // shown number take its new colour.
    private static void RefreshColours()
    {
        if (!MatchTileColours.Refresh())
        {
            return;
        }

        int recoloured = MatchTileLists.Recolour();
        if (recoloured > 0)
        {
            Plugin.L.LogInfo($"T7UI {FeatureTable.MatchTiles} colours updated: {LogText.Count(recoloured, "shown number")} recoloured");
        }
    }

    // The once-a-session fact the frame step owes: the size of the first expanded tile once its
    // layout has run. The reasons tiles kept the game's look are reported by the walks, the lists
    // leaving the screen and the switch-off, with their real counts.
    private static void LogFacts()
    {
        MatchTileLink? link = s_sizeLink;
        if (link is null || s_frame - s_sizeFrame < SizeDelayFrames)
        {
            return;
        }

        s_sizeLink = null;
        s_sizeLogged = true;
        if (!MatchTileLists.TryGetLink(link.Pointer, out _))
        {
            return;
        }

        if (!T7UISettings.DebugLogOn)
        {
            return;
        }

        IResolvedStyle tile = link.Row.resolvedStyle;
        IResolvedStyle line = link.Line.resolvedStyle;
        Plugin.L.LogInfo(MatchTileLines.TileSize(tile.width, tile.height, line.width, line.height));
    }

    // General.DebugLog: one snapshot of the counters after each settings check (REQ-SET-05).
    private static void LogCounts()
    {
        s_countsVersion = T7UISettings.Version;
        Plugin.L.LogInfo(DebugLines.Counts(
            FeatureTable.MatchTiles,
            ("applied", IsApplied ? 1 : 0),
            ("lists", MatchTileLists.ListCount),
            ("texts", MatchTileLists.LinkCount),
            ("book texts", Book.Count),
            ("failed", MatchTileLists.Failed)));
    }
}
