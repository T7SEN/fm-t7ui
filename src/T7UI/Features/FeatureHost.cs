// SPDX-License-Identifier: GPL-3.0-only
using HarmonyLib;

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
    // Made once: a method group makes a new delegate on every use in C# 10.
    private static readonly Action InstallStep = InstallSwitchedOn;
    private static readonly Action CellsStep = StaffCellEngine.Tick;
    private static readonly Action FiltersStep = StaffSearchFilters.Tick;

    private static Harmony? s_harmony;
    private static bool s_cellsTried;
    private static bool s_cellsReady;
    private static bool s_filtersTried;
    private static bool s_filtersReady;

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
    }

    // Tried once. A failed install switches both staff features off with its reason, so the
    // badge, panel and report show why (REQ-CORE-05, REQ-HEALTH-05).
    private static void InstallSwitchedOn()
    {
        InstallCells();
        InstallFilters();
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
