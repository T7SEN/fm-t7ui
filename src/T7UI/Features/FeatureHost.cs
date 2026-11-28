// SPDX-License-Identifier: GPL-3.0-only
using HarmonyLib;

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
/// runs their frame step (coding patterns section 1). A feature switched off from the start
/// patches no game method, so a frame-time run with T7UI switched off is the game's own
/// (performance budgets section 2). Patches stay installed after a switch-off; every patch body
/// checks its feature's switch first. Main thread only.
/// </summary>
internal static class FeatureHost
{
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

    /// <summary>Main thread, every frame. Each step runs in its own tool guard.</summary>
    internal static void Tick()
    {
        _ = SafeHook.RunTool("feature-install", InstallStep);

        if (s_cellsReady)
        {
            _ = SafeHook.RunTool("staff-cells-tick", CellsStep);
        }

        if (s_filtersReady)
        {
            _ = SafeHook.RunTool("staff-filters-tick", FiltersStep);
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
            // Full headers are optional (D-045): one warning, the cells go on.
            s_headersReady = false;
            Plugin.L.LogWarning($"T7UI {FeatureTable.SquadCondition} full headers stopped: {HeadersTickTool} stopped after repeated errors; the cells go on");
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
        InstallCells();
        InstallFilters();
        InstallSquad();
        InstallHeaders();
        InstallMerged();
        InstallMatchTiles();
    }

    // Merged technicals have their own patches (feature 2); a failed install switches only that feature off.
    private static void InstallMerged()
    {
        if (s_mergedTried || !FeatureTable.IsSwitchedOn(FeatureTable.MergedTechnicals))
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
    // match-tiles off.
    private static void InstallMatchTiles()
    {
        if (s_matchTilesTried || !FeatureTable.IsSwitchedOn(FeatureTable.MatchTiles))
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

    private static void InstallSquad()
    {
        if (s_squadTried
            || !(FeatureTable.IsSwitchedOn(FeatureTable.SquadCondition) || FeatureTable.IsSwitchedOn(FeatureTable.Jadedness)))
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

    private static void InstallCells()
    {
        if (s_cellsTried
            || !(FeatureTable.IsSwitchedOn(FeatureTable.StaffNumbers) || FeatureTable.IsSwitchedOn(FeatureTable.StaffSearch)))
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
