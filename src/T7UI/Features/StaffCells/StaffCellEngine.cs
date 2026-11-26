// SPDX-License-Identifier: GPL-3.0-only
using HarmonyLib;

using T7UI.Core;
using T7UI.Core.StaffTable;
using T7UI.Guard;

namespace T7UI.Features.StaffCells;

/// <summary>
/// The shared engine of the staff-numbers and staff-search features (REQ-STAFF-01 to
/// REQ-STAFF-04, REQ-STAFF-06, decision D-016). Staff word cells are pointed at the game's own
/// number binding, so the game binds, updates and recycles the number itself: the profile-style
/// cells when they bind, the table word cells when their table creates them, and the scout and
/// data-table cells where their anchors resolve. A guard on the game's value callback keeps the
/// game's own word for any value that is not a whole number from 1 to 20. Switch changes apply
/// live both ways with one bounded walk per change (REQ-SET-02). Main thread only.
/// </summary>
internal static class StaffCellEngine
{
    // Loose cells (profile and scout) remembered at once, and cells per tracked table.
    private const int MaxLooseCells = 4096;
    private const int MaxCellsPerTable = 16384;

    private const string RestoreTool = "staff-cells-restore";
    private const string ApplyTool = "staff-cells-apply";
    private const string PendingTool = "staff-cells-pending";
    private const string AttachWalkTool = "staff-cells-attach-walk";

    // Made once: a method group makes a new delegate on every use in C# 10.
    private static readonly Action RemoveNumbersBody = static () => ApplyFeature(StaffFeature.Numbers, on: false);
    private static readonly Action RemoveSearchBody = static () => ApplyFeature(StaffFeature.Search, on: false);
    private static readonly Action NumbersOnBody = static () => ApplyFeature(StaffFeature.Numbers, on: true);
    private static readonly Action SearchOnBody = static () => ApplyFeature(StaffFeature.Search, on: true);
    private static readonly Action PendingBody = StaffValueGuard.RestorePending;
    private static readonly Action AttachWalkBody = StaffTables.WalkQueued;

    private static bool s_routesLogged;

    /// <summary>True once Install succeeded; every patch body returns at once before that.</summary>
    internal static bool IsReady { get; private set; }

    /// <summary>Every cell switched to a number, for the value guard's single lookup.</summary>
    internal static StaffCellBook Book { get; } = new(MaxLooseCells, MaxCellsPerTable);

    /// <summary>The state each feature was last applied in.</summary>
    internal static StaffSwitches Switches { get; private set; } = new(numbersOn: false, searchOn: false);

    /// <summary>
    /// Resolves every anchor by name and installs the patches. Never throws. Returns null when
    /// ready, otherwise a short reason such as "SI.Bindable.SIText.BindToData not found"; the
    /// caller then disables both staff features with that reason (REQ-CORE-05).
    /// </summary>
    internal static string? Install(Harmony harmony)
    {
        if (IsReady)
        {
            return null;
        }

        try
        {
            // The optional places first: their switches must be set before any patch can run.
            string? functions = StaffFunctions.Resolve();
            StaffTables.DataTables = functions is null;
            StaffLooseCells.ScoutCells = functions is null;
            if (functions is not null)
            {
                Plugin.L.LogWarning(StaffCellLines.PlaceSkipped(StaffFeatures.NumbersId, "data-table cells", functions));
                Plugin.L.LogWarning(StaffCellLines.PlaceSkipped(StaffFeatures.NumbersId, "scout assignment cells", functions));
            }

            string? reason = StaffCellPatches.Install(harmony);
            if (reason is not null)
            {
                return LogText.OneLine(reason);
            }

            Switches = new StaffSwitches(FeatureTable.IsOn(FeatureTable.StaffNumbers), FeatureTable.IsOn(FeatureTable.StaffSearch));
            IsReady = true;
            Plugin.L.LogInfo(StaffCellLines.Installed(StaffTables.DataTables, StaffLooseCells.ScoutCells));
            return null;
        }
        catch (Exception ex)
        {
            return LogText.OneLine(ex.GetType().Name + ": " + ex.Message);
        }
    }

    /// <summary>
    /// Main thread, every frame, inside SafeHook.RunTool. Gives waiting cells their word binding
    /// back, applies switch changes live and sets the cells of tables that came back on screen;
    /// otherwise it only compares two switches.
    /// </summary>
    internal static void Tick()
    {
        if (!IsReady)
        {
            return;
        }

        if (StaffValueGuard.HasPending)
        {
            _ = SafeHook.RunTool(PendingTool, PendingBody);
        }

        StaffWordSource.TickLookup(Book.Count > 0);
        Update(StaffFeature.Numbers);
        Update(StaffFeature.Search);
        if (StaffTables.HasQueued)
        {
            _ = SafeHook.RunTool(AttachWalkTool, AttachWalkBody);
        }
    }

    /// <summary>
    /// Puts the game's words back on every live cell of the feature. Called after the fail-safe
    /// switched the feature off; never throws into game code. Inside a patched game method (any
    /// feature body run by SafeHook.Run, the filters' included) the work waits for the next frame
    /// step, so no binding changes inside a game callback.
    /// </summary>
    internal static void Remove(string featureId)
    {
        try
        {
            if (!IsReady)
            {
                return;
            }

            StaffFeature feature = string.Equals(featureId, FeatureTable.StaffSearch, StringComparison.Ordinal)
                ? StaffFeature.Search
                : StaffFeature.Numbers;
            if (SafeHook.InGameMethod)
            {
                Switches.RequestRemove(feature);
                return;
            }

            if (Switches.ForceOff(feature))
            {
                _ = SafeHook.RunTool(RestoreTool, feature == StaffFeature.Search ? RemoveSearchBody : RemoveNumbersBody);
            }
        }
        catch (Exception)
        {
            // The feature is already off; a failed removal must not reach game code.
        }
    }

    private static void Update(StaffFeature feature)
    {
        string id = StaffFeatures.Id(feature);
        SwitchChange change = Switches.Update(feature, FeatureTable.IsOn(id));
        if (change == SwitchChange.None)
        {
            return;
        }

        bool on = change == SwitchChange.TurnedOn;
        if (on)
        {
            StaffValueGuard.ResetOk(feature);
        }

        Action body = feature == StaffFeature.Search
            ? (on ? SearchOnBody : RemoveSearchBody)
            : (on ? NumbersOnBody : RemoveNumbersBody);
        _ = SafeHook.RunTool(on ? ApplyTool : RestoreTool, body);
    }

    // One bounded walk: the feature's tracked tables, and for staff-numbers the live panels' profile
    // and scout cells. Runs as a tool, so the forced-error switch only throws in game methods (D-017).
    private static void ApplyFeature(StaffFeature feature, bool on)
    {
        if (!on)
        {
            StaffValueGuard.ClearPending();
        }

        int columnCells = 0;
        int rowCells = 0;
        StaffTables.Failed = 0;
        StaffTables.Apply(feature, on, ref columnCells, ref rowCells);
        int texts = 0;
        int panelFailures = 0;
        if (feature == StaffFeature.Numbers && (on || StaffLooseCells.AnyChanged))
        {
            StaffLooseCells.ForgetChecks();
            texts = StaffPanels.Apply(on);
            panelFailures = StaffPanels.Failed;
        }

        if (!on)
        {
            _ = Book.RemoveLooseOf(feature);
            if (!s_routesLogged && (columnCells > 0 || rowCells > 0))
            {
                s_routesLogged = true;
                Plugin.L.LogInfo(StaffCellLines.RestoreRoutes(columnCells, rowCells));
            }
        }

        Plugin.L.LogInfo($"T7UI {StaffFeatures.Id(feature)} switched {(on ? "on" : "off")} live: {columnCells + rowCells} table cell visits, {texts} profile or scout texts");
        int failed = StaffTables.Failed + panelFailures;
        if (failed > 0)
        {
            Plugin.L.LogWarning($"T7UI {StaffFeatures.Id(feature)} could not set {failed} cells; they change at their next bind or table rebuild");
        }
    }
}
