// SPDX-License-Identifier: GPL-3.0-only
using HarmonyLib;

using T7UI.Core.Health;
using T7UI.Dev;
using T7UI.Features.MatchTiles;
using T7UI.Features.MergedTechnicals;
using T7UI.Features.SquadCells;
using T7UI.Features.SquadHeaders;
using T7UI.Features.StaffCells;
using T7UI.Features.StaffSearch;
using T7UI.Guard;

namespace T7UI.Features;

/// <summary>
/// Installs the user features' game patches the first time one of their switches is on, then
/// runs their frame step. A feature switched off from the start patches no game method, so a
/// frame-time run with T7UI switched off is the game's own. Patches stay installed after a switch-off; every patch body
/// checks its feature's switch first. Before the first install, the features
/// Dev.SimulateMissingAnchors lists switch themselves off as after a failed resolve (the
/// patch-day dry run, decision D-065), so they install nothing of their own. Main thread only.
/// </summary>
internal static class FeatureHost
{
    private const string CellsTickTool = "staff-cells-tick";
    private const string FiltersTickTool = "staff-filters-tick";
    private const string SquadTickTool = "squad-cells-tick";
    private const string HeadersTickTool = "squad-headers-tick";
    private const string MergedTickTool = "merged-technicals-tick";
    private const string MatchTilesTickTool = "match-tiles-tick";

    // Made once: a method group makes a new delegate on every use in C# 10.
    private static readonly Action InstallStep = InstallSwitchedOn;
    private static readonly Action CellsStep = StaffCellEngine.Tick;
    private static readonly Action FiltersStep = StaffSearchFilters.Tick;
    private static readonly Action SquadStep = SquadCellEngine.Tick;
    private static readonly Action HeadersStep = FullHeaders.Tick;
    private static readonly Action MergedStep = MergedEngine.Tick;
    private static readonly Action MatchTilesStep = MatchTileEngine.Tick;

    private static Harmony? s_harmony;
    private static bool s_cellsTried;
    private static bool s_cellsReady;
    private static bool s_filtersTried;
    private static bool s_filtersReady;
    private static bool s_squadTried;
    private static bool s_squadReady;
    private static bool s_headersTried;
    private static bool s_headersReady;
    private static bool s_mergedTried;
    private static bool s_mergedReady;
    private static bool s_matchTilesTried;
    private static bool s_matchTilesReady;
    private static bool s_simulated;

    /// <summary>Main thread, every frame. Each step runs in its own tool guard.</summary>
    internal static void Tick()
    {
        _ = SafeHook.RunTool("feature-install", InstallStep);

        if (s_cellsReady && !SafeHook.RunTool(CellsTickTool, CellsStep) && SafeHook.IsDisabled(CellsTickTool))
        {
            // The staff cells' frame step applies every live switch and screen change: once it has
            // stopped for the session, both staff features say so and their removers run (REQ-HEALTH-05).
            s_cellsReady = false;
            string reason = CellsTickTool + " stopped after repeated errors";
            FeatureTable.ResolveFailed(FeatureTable.StaffNumbers, reason);
            FeatureTable.ResolveFailed(FeatureTable.StaffSearch, reason);
        }

        if (s_filtersReady && !SafeHook.RunTool(FiltersTickTool, FiltersStep) && SafeHook.IsDisabled(FiltersTickTool))
        {
            // The filter levels belong to staff-search (REQ-HEALTH-05).
            s_filtersReady = false;
            FeatureTable.ResolveFailed(FeatureTable.StaffSearch, FiltersTickTool + " stopped after repeated errors");
        }

        if (s_squadReady && !SafeHook.RunTool(SquadTickTool, SquadStep) && SafeHook.IsDisabled(SquadTickTool))
        {
            // The squad frame step stopped for the session: say so on both features (REQ-HEALTH-05).
            s_squadReady = false;
            string reason = SquadTickTool + " stopped after repeated errors";
            FeatureTable.ResolveFailed(FeatureTable.SquadCondition, reason);
            FeatureTable.ResolveFailed(FeatureTable.Jadedness, reason);
        }

        if (s_headersReady && !SafeHook.RunTool(HeadersTickTool, HeadersStep) && SafeHook.IsDisabled(HeadersTickTool))
        {
            // Full headers are optional (D-045): they go back to the game's text and stop for the
            // session with one warning, as when one of their own tools stops; the cells go on.
            s_headersReady = false;
            FullHeaders.Stop(HeadersTickTool);
        }

        if (s_mergedReady && !SafeHook.RunTool(MergedTickTool, MergedStep) && SafeHook.IsDisabled(MergedTickTool))
        {
            // The merged-technicals frame step stopped for the session: say so on the feature (REQ-HEALTH-05).
            s_mergedReady = false;
            FeatureTable.ResolveFailed(FeatureTable.MergedTechnicals, MergedTickTool + " stopped after repeated errors");
        }

        if (s_matchTilesReady && !SafeHook.RunTool(MatchTilesTickTool, MatchTilesStep) && SafeHook.IsDisabled(MatchTilesTickTool))
        {
            // The match tiles' frame step stopped for the session: say so on the feature (REQ-HEALTH-05).
            s_matchTilesReady = false;
            FeatureTable.ResolveFailed(FeatureTable.MatchTiles, MatchTilesTickTool + " stopped after repeated errors");
        }
    }

    // Tried once. A failed install switches its features off with its reason, so the badge,
    // panel and report show why (REQ-CORE-05, REQ-HEALTH-05). The staff and squad engines are
    // installed apart, so a failure of one never switches off the other's features.
    private static void InstallSwitchedOn()
    {
        // One bool test per frame once the dry run has been applied.
        if (!s_simulated)
        {
            SimulateMissingAnchors();
        }

        InstallCells();
        InstallFilters();
        InstallSquad();
        InstallHeaders();
        InstallMerged();
        InstallMatchTiles();
    }

    // The patch-day dry run, once a session and before any install: each listed feature takes
    // the path of a real missing anchor (REQ-CORE-05), so the log line, the badge, the panel and
    // the report show it, with a reason that says it is simulated. The flag is set first, so a
    // failure here is never repeated every frame.
    private static void SimulateMissingAnchors()
    {
        s_simulated = true;
        IReadOnlyList<string> ids = DevSettings.MissingAnchors.Ids;
        for (int i = 0; i < ids.Count; i++)
        {
            FeatureTable.ResolveFailed(ids[i], SimulatedAnchors.Reason);
        }
    }

    // Merged technicals have their own patches (feature 2); a failed install switches only that
    // feature off. IsOn, so a feature already switched off for the session patches nothing.
    private static void InstallMerged()
    {
        if (s_mergedTried || !FeatureTable.IsOn(FeatureTable.MergedTechnicals))
        {
            return;
        }

        s_mergedTried = true;
        string? reason = MergedEngine.Install(Harmony());
        s_mergedReady = reason is null;
        if (reason is not null)
        {
            FeatureTable.ResolveFailed(FeatureTable.MergedTechnicals, reason);
        }
    }

    // The match tiles have their own engine and fail-safe (D-043): a failed install switches only
    // match-tiles off. IsOn, as for merged technicals.
    private static void InstallMatchTiles()
    {
        if (s_matchTilesTried || !FeatureTable.IsOn(FeatureTable.MatchTiles))
        {
            return;
        }

        s_matchTilesTried = true;
        string? reason = MatchTileEngine.Install(Harmony());
        s_matchTilesReady = reason is null;
        if (reason is not null)
        {
            FeatureTable.ResolveFailed(FeatureTable.MatchTiles, reason);
        }
    }

    // Shared by squad-condition and jadedness: it installs while either is on, and each feature's
    // bodies check their own state, so one feature switched off for the session leaves the
    // other working.
    private static void InstallSquad()
    {
        if (s_squadTried
            || !(FeatureTable.IsOn(FeatureTable.SquadCondition) || FeatureTable.IsOn(FeatureTable.Jadedness)))
        {
            return;
        }

        s_squadTried = true;
        string? reason = SquadCellEngine.Install(Harmony());
        s_squadReady = reason is null;
        if (reason is not null)
        {
            FeatureTable.ResolveFailed(FeatureTable.SquadCondition, reason);
            FeatureTable.ResolveFailed(FeatureTable.Jadedness, reason);
        }
    }

    // Full headers are an optional place of squad-condition: a failed install logs one warning
    // and the cells go on without them. IsOn, as for the filters.
    private static void InstallHeaders()
    {
        if (s_headersTried || !FeatureTable.IsOn(FeatureTable.SquadCondition))
        {
            return;
        }

        s_headersTried = true;
        string? reason = FullHeaders.Install(Harmony());
        s_headersReady = reason is null;
        if (reason is not null)
        {
            Plugin.L.LogWarning($"T7UI {FeatureTable.SquadCondition} full headers skipped: {reason}");
        }
    }

    // Shared by staff-numbers and staff-search, as the squad engine is shared.
    private static void InstallCells()
    {
        if (s_cellsTried
            || !(FeatureTable.IsOn(FeatureTable.StaffNumbers) || FeatureTable.IsOn(FeatureTable.StaffSearch)))
        {
            return;
        }

        s_cellsTried = true;
        string? reason = StaffCellEngine.Install(Harmony());
        s_cellsReady = reason is null;
        if (reason is not null)
        {
            FeatureTable.ResolveFailed(FeatureTable.StaffNumbers, reason);
            FeatureTable.ResolveFailed(FeatureTable.StaffSearch, reason);
        }
    }

    // The staff search filters belong to staff-search only; their failure leaves staff-numbers on.
    // IsOn, not IsSwitchedOn: when the cell engine's install has already switched staff-search
    // off, the filters patch nothing.
    private static void InstallFilters()
    {
        if (s_filtersTried || !FeatureTable.IsOn(FeatureTable.StaffSearch))
        {
            return;
        }

        s_filtersTried = true;
        string? reason = StaffSearchFilters.Install(Harmony());
        s_filtersReady = reason is null;
        if (reason is not null)
        {
            FeatureTable.ResolveFailed(FeatureTable.StaffSearch, reason);
        }
    }

    private static Harmony Harmony()
    {
        return s_harmony ??= new Harmony(Plugin.Guid);
    }
}
