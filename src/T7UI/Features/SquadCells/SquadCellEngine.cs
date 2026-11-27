// SPDX-License-Identifier: GPL-3.0-only
using HarmonyLib;

using SI.Bindable;

using T7UI.Core;
using T7UI.Core.Squad;
using T7UI.Core.StaffTable;
using T7UI.Guard;

namespace T7UI.Features.SquadCells;

/// <summary>
/// The shared engine of the squad-condition and jadedness features (REQ-SQUAD-01 to
/// REQ-SQUAD-04, REQ-SQUAD-06). In the Squad and Tactics tables T7UI adds the game's own SIText
/// next to the game's icon when the table makes the cell: Condition and Match Sharpness as a
/// coloured percentage in place of their icons (the injury icon stays for injured players),
/// jadedness as a coloured number in place of the Fatigue column's icon, and the game's own
/// morale word next to the icon-only Morale column's icon. The game binds and recycles these
/// texts with the row; a guard on the game's value callback decides number or icon. T7UI never
/// adds a column or changes a table view. Switch and colour changes apply live with one bounded
/// walk per change (REQ-SET-02). Main thread only.
/// </summary>
internal static class SquadCellEngine
{
    // Live tables and texts per table the book holds at once.
    private const int MaxTables = 32;
    private const int MaxTextsPerTable = 4096;

    private const string ApplyTool = "squad-cells-apply";
    private const string RestoreTool = "squad-cells-restore";
    private const string BindTool = "squad-cells-bind";
    private const string PendingTool = "squad-cells-pending";
    private const string ColoursTool = "squad-cells-colours";
    private const string AttachWalkTool = "squad-cells-attach-walk";
    private const string PanelWalkTool = "squad-cells-panel-walk";

    // Made once: a method group makes a new delegate on every use in C# 10.
    private static readonly Action ConditionOnBody = static () => ApplyFeature(SquadFeature.Condition, on: true);
    private static readonly Action ConditionOffBody = static () => ApplyFeature(SquadFeature.Condition, on: false);
    private static readonly Action JadednessOnBody = static () => ApplyFeature(SquadFeature.Jadedness, on: true);
    private static readonly Action JadednessOffBody = static () => ApplyFeature(SquadFeature.Jadedness, on: false);
    private static readonly Action BindBody = SquadTables.BindQueued;
    private static readonly Action PendingBody = SquadTables.InsertPending;
    private static readonly Action ColoursBody = RefreshColours;
    private static readonly Action AttachWalkBody = WalkQueued;
    private static readonly Action PanelWalkBody = WalkPanels;
    private static readonly Func<SquadCellLink, bool> RecolourBody = SquadValueGuard.Recolour;

    private static bool s_missingLogged;
    private static bool s_attachFailedLogged;

    // Set when the open screens must be walked at the next frame step: after the install, and when
    // a feature turns on while no squad table was seen, a table already on screen made no cells.
    private static bool s_panelWalkNeeded;

    /// <summary>True once Install succeeded; every patch body returns at once before that.</summary>
    internal static bool IsReady { get; private set; }

    /// <summary>Every text T7UI added, for the game callbacks' single lookup.</summary>
    internal static SquadCellBook Book { get; } = new(MaxTables, MaxTextsPerTable);

    /// <summary>The state each feature was last applied in.</summary>
    internal static SquadSwitches Switches { get; private set; } = new(conditionOn: false, jadednessOn: false);

    /// <summary>The value callback calls counted since the last read, then starts again from 0 (Dev.FrameTimer).</summary>
    internal static int TakeValueCalls()
    {
        return SquadCellPatches.TakeValueCalls();
    }

    /// <summary>
    /// Resolves every anchor by name and installs the patches. Never throws. Returns null when
    /// ready, otherwise a short reason; the caller then disables both squad features with it
    /// (REQ-CORE-05).
    /// </summary>
    internal static string? Install(Harmony harmony)
    {
        if (IsReady)
        {
            return null;
        }

        try
        {
            // The morale word is an optional place: its own anchors decide whether it runs.
            string? moraleReason = CheckMoraleWord();
            SquadTexts.MoraleWordOn = moraleReason is null;

            // The bindings and colours first: a patch must never meet them missing.
            SquadTexts.Prepare();
            _ = SquadColours.Refresh();
            string? reason = SquadCellPatches.Install(harmony);
            if (reason is not null)
            {
                return LogText.OneLine(reason);
            }

            Switches = new SquadSwitches(FeatureTable.IsOn(FeatureTable.SquadCondition), FeatureTable.IsOn(FeatureTable.Jadedness));
            IsReady = true;
            s_panelWalkNeeded = true;
            Plugin.L.LogInfo("T7UI squad-cells installed: " + SquadCellPatches.PatchedList);
            if (moraleReason is not null)
            {
                Plugin.L.LogWarning($"T7UI {FeatureTable.SquadCondition} place skipped: morale word ({LogText.OneLine(moraleReason)}); the other squad cells run");
            }

            return null;
        }
        catch (Exception ex)
        {
            return LogText.OneLine(ex.GetType().Name + ": " + ex.Message);
        }
    }

    /// <summary>
    /// Main thread, every frame, inside SafeHook.RunTool. Switches both squad features off when a
    /// bookkeeping tool was stopped, binds texts made in rows already bound, applies switch and
    /// colour changes live, finds the tables already on screen after the install and sets the
    /// cells of tables that came back on screen; otherwise it only compares two switches, a
    /// number and a few counts.
    /// </summary>
    internal static void Tick()
    {
        if (!IsReady)
        {
            return;
        }

        if (SquadTools.HasPending)
        {
            SquadTools.ReportPending();
        }

        SquadPanels.ReleaseOld();
        if (SquadTables.HasBindQueue)
        {
            _ = SquadTools.Run(BindTool, BindBody);
        }

        if (SquadTables.HasPendingCells)
        {
            _ = SquadTools.Run(PendingTool, PendingBody);
        }

        Update(SquadFeature.Condition);
        Update(SquadFeature.Jadedness);
        if (!SquadColours.IsCurrent)
        {
            _ = SquadTools.Run(ColoursTool, ColoursBody);
        }

        if (s_panelWalkNeeded)
        {
            s_panelWalkNeeded = false;
            _ = SquadTools.Run(PanelWalkTool, PanelWalkBody);
        }

        if (SquadTables.HasQueued)
        {
            _ = SquadTools.Run(AttachWalkTool, AttachWalkBody);
        }

        if (SquadTools.HasPending)
        {
            SquadTools.ReportPending();
        }

        if (!s_missingLogged && SquadTables.Missing > 0)
        {
            s_missingLogged = true;
            // An empty row (a Tactics substitute slot with no player) has no Morale content, so this is a fact, not a fault.
            Plugin.L.LogInfo($"T7UI squad-cells fact: {SquadTables.Missing} cells kept the game's look: the game's element did not appear within ten seconds, for example in empty rows (first in column {SquadTables.MissingWhere})");
        }
    }

    /// <summary>
    /// Takes the feature's changes back out after the fail-safe switched it off ("squad-condition"
    /// or "jadedness"). Never throws; inside a patched game method the work waits for the next
    /// frame step.
    /// </summary>
    internal static void Remove(string featureId)
    {
        try
        {
            if (!IsReady)
            {
                return;
            }

            SquadFeature feature = string.Equals(featureId, FeatureTable.Jadedness, StringComparison.Ordinal)
                ? SquadFeature.Jadedness
                : SquadFeature.Condition;
            if (SafeHook.InGameMethod)
            {
                Switches.RequestRemove(feature);
                return;
            }

            if (Switches.ForceOff(feature))
            {
                _ = SquadTools.Run(RestoreTool, feature == SquadFeature.Jadedness ? JadednessOffBody : ConditionOffBody);
            }
        }
        catch (Exception)
        {
            // The feature is already off; a failed removal must not reach game code.
        }
    }

    private static void Update(SquadFeature feature)
    {
        SwitchChange change = Switches.Update(feature, FeatureTable.IsOn(SquadFeatures.Id(feature)));
        if (change == SwitchChange.None)
        {
            return;
        }

        bool on = change == SwitchChange.TurnedOn;
        if (on)
        {
            SquadValueGuard.ResetOk(feature);

            // No squad table seen since the install: one on screen may have made its cells before.
            if (!SquadTables.AnySeen)
            {
                s_panelWalkNeeded = true;
            }
        }

        Action body = feature == SquadFeature.Jadedness
            ? (on ? JadednessOnBody : JadednessOffBody)
            : (on ? ConditionOnBody : ConditionOffBody);
        _ = SquadTools.Run(on ? ApplyTool : RestoreTool, body);
    }

    // One bounded walk of the tracked tables for the feature's columns; switched off, the texts the
    // walk did not reach go too. Runs as a tool, so the forced-error switch only throws in game
    // methods (D-017).
    private static void ApplyFeature(SquadFeature feature, bool on)
    {
        SquadTables.ResetCounts();
        if (!on)
        {
            SquadTables.ForgetBinds(feature);
        }

        SquadTables.Apply(feature);
        int failed = SquadTables.Failed;
        int removed = SquadTables.Removed;
        if (!on)
        {
            removed += SquadLinks.RemoveFeature(feature, ref failed);
        }

        string id = SquadFeatures.Id(feature);
        Plugin.L.LogInfo(on
            ? $"T7UI {id} switched on live: {SquadTables.Visits} cell visits, {SquadTables.Added} texts added, {SquadTables.Bound} bound at once"
            : $"T7UI {id} switched off live: {SquadTables.Visits} cell visits, {removed} texts removed");
        if (failed > 0)
        {
            Plugin.L.LogWarning($"T7UI {id} could not set {failed} cells; they change when their table is rebuilt");
        }
    }

    // A settings check: the colours are worked out again; only when a band changed does every
    // shown number take its new colour.
    private static void RefreshColours()
    {
        if (!SquadColours.Refresh())
        {
            return;
        }

        int recoloured = SquadLinks.ForEachShown(RecolourBody);
        if (recoloured > 0)
        {
            Plugin.L.LogInfo($"T7UI squad-cells colours updated: {recoloured} shown numbers recoloured");
        }
    }

    // The morale word's anchors; a failure to read them skips only that place.
    private static string? CheckMoraleWord()
    {
        try
        {
            return SquadCellPatches.CheckMoraleWord();
        }
        catch (Exception ex)
        {
            return ex.GetType().Name + ": " + ex.Message;
        }
    }

    // The open screens, once: every table on screen goes through the attach path, then the queued
    // walk sets its cells in this same frame step.
    private static void WalkPanels()
    {
        IReadOnlyList<StreamedTable> found = SquadPanels.FindTables();
        int failed = SquadPanels.Failed;
        int before = SquadTables.Count;
        int count = found.Count;
        for (int i = 0; i < count; i++)
        {
            try
            {
                SquadTables.OnAttached(found[i]);
            }
            catch (Exception)
            {
                failed++;
            }
        }

        int tables = SquadTables.Count - before;
        Plugin.L.LogInfo(failed > 0
            ? $"T7UI squad-cells open screens walked: {count} tables checked, {tables} squad and tactics tables found; {failed} failed"
            : $"T7UI squad-cells open screens walked: {count} tables checked, {tables} squad and tactics tables found");
    }

    private static void WalkQueued()
    {
        SquadTables.ResetCounts();
        SquadTables.WalkQueued();
        if (SquadTables.Failed > 0 && !s_attachFailedLogged)
        {
            s_attachFailedLogged = true;
            Plugin.L.LogWarning($"T7UI squad-cells could not set {SquadTables.Failed} cells of tables that came back on screen; they change when their table is rebuilt");
        }
    }
}
