// SPDX-License-Identifier: GPL-3.0-only
using HarmonyLib;

using SI.Bindable;

using T7UI.Core;
using T7UI.Core.Settings;
using T7UI.Core.Squad;
using T7UI.Core.StaffTable;
using T7UI.Guard;
using T7UI.Settings;

using Screen = T7UI.Core.Settings.Screen;

namespace T7UI.Features.SquadCells;

/// <summary>
/// The shared engine of the squad-condition and jadedness features (REQ-SQUAD-01 to
/// REQ-SQUAD-04, REQ-SQUAD-06). In the Squad and Tactics tables T7UI adds the game's own SIText
/// next to the game's icon when the table makes the cell: Condition and Match Sharpness as a
/// coloured percentage in place of their icons (the injury icon stays for injured players),
/// jadedness as a coloured number in place of the Fatigue column's icon, and in both Morale
/// columns the game's own morale word with the game's Morale icon hidden (D-051). The game
/// binds and recycles these texts with the row; a guard on the game's value callback decides
/// number or icon. T7UI never adds a column or changes a table view. Switch and colour changes
/// apply live with one bounded walk per change (REQ-SET-02). The SquadTable and TacticsTable
/// screen switches gate both features per table kind and apply live too (REQ-SET-04). Main
/// thread only.
/// </summary>
internal static class SquadCellEngine
{
    /// <summary>The feature name of the engine's General.DebugLog lines.</summary>
    internal const string DebugFeature = "squad-cells";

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
    private const string ScreensTool = "squad-cells-screens";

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
    private static readonly Action ScreensBody = ApplyScreens;
    private static readonly Func<SquadCellLink, bool> RecolourBody = SquadValueGuard.Recolour;

    private static bool s_missingLogged;
    private static bool s_attachFailedLogged;

    // Set when the open screens must be walked at the next frame step: after the install, and when
    // a feature turns on while no squad table was seen, a table already on screen made no cells.
    private static bool s_panelWalkNeeded;

    // The screen switches as last applied, and for the screens step the snapshot before them and
    // which features the same frame step already walked through their own switch change.
    private static ScreenSwitches s_screens;
    private static ScreenSwitches s_screensBefore;
    private static bool s_conditionSwitched;
    private static bool s_jadednessSwitched;

    // The settings version of the last debug counts line.
    private static int s_countsVersion = int.MinValue;

    /// <summary>True once Install succeeded; every patch body returns at once before that.</summary>
    internal static bool IsReady { get; private set; }

    /// <summary>Every text T7UI added, for the game callbacks' single lookup.</summary>
    internal static SquadCellBook Book { get; } = new(MaxTables, MaxTextsPerTable);

    /// <summary>The state each feature was last applied in.</summary>
    internal static SquadSwitches Switches { get; private set; } = new(conditionOn: false, jadednessOn: false);

    /// <summary>
    /// True when the table kind's screen switch is on as the engine last applied it (REQ-SET-04);
    /// read once when a table is classified, never per cell.
    /// </summary>
    internal static bool ScreenApplied(SquadTableKind kind)
    {
        return SquadTableScreens.IsOn(kind, s_screens);
    }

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

            // The bindings, colours and screens first: a patch must never meet them missing.
            s_screens = T7UISettings.Screens;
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
            if (T7UISettings.DebugLogOn)
            {
                Plugin.L.LogInfo(DebugLines.InstallDetail(DebugFeature, ex.ToString()));
            }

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

        // A screen change first marks the tables of its kind, so a feature switched in the same
        // settings check walks with the new screens; the screens step then walks only the features
        // whose own switch did not change.
        ScreenSwitches screens = T7UISettings.Screens;
        bool screensChanged = screens != s_screens;
        if (screensChanged)
        {
            s_screensBefore = s_screens;
            s_screens = screens;
            MarkScreens();
        }

        s_conditionSwitched = Update(SquadFeature.Condition);
        s_jadednessSwitched = Update(SquadFeature.Jadedness);
        if (screensChanged)
        {
            _ = SquadTools.Run(ScreensTool, ScreensBody);
        }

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

        if (!s_missingLogged && SquadTables.Missing > 0 && T7UISettings.DebugLogOn)
        {
            s_missingLogged = true;
            // An empty row (a Tactics substitute slot with no player) has no Morale content, so this is a fact, not a fault.
            Plugin.L.LogInfo(DebugLines.Fact(DebugFeature, $"{LogText.Count(SquadTables.Missing, "cell")} kept the game's look: the game's element did not appear within ten seconds, for example in empty rows (first in column {SquadTables.MissingWhere})"));
        }

        if (T7UISettings.DebugLogOn && s_countsVersion != T7UISettings.Version)
        {
            s_countsVersion = T7UISettings.Version;
            LogCounts();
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

    // True when the feature's own switch changed and its walk ran.
    private static bool Update(SquadFeature feature)
    {
        SwitchChange change = Switches.Update(feature, FeatureTable.IsOn(SquadFeatures.Id(feature)));
        if (change == SwitchChange.None)
        {
            return false;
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
        return true;
    }

    // Every tracked table of a kind whose screen changed takes the new state.
    private static void MarkScreens()
    {
        IReadOnlyList<SquadTableKind> kinds = SquadTableScreens.TableKinds;
        for (int i = 0; i < kinds.Count; i++)
        {
            SquadTableKind kind = kinds[i];
            if (SquadTableScreens.Changed(kind, s_screens, s_screensBefore))
            {
                SquadTables.SetScreen(kind, SquadTableScreens.IsOn(kind, s_screens));
            }
        }
    }

    // A live screen switch: one bounded walk of the kind's tables per feature that is applied and
    // was not just walked through its own switch, and one line per feature and screen.
    private static void ApplyScreens()
    {
        IReadOnlyList<SquadTableKind> kinds = SquadTableScreens.TableKinds;
        for (int i = 0; i < kinds.Count; i++)
        {
            SquadTableKind kind = kinds[i];
            if (!SquadTableScreens.Changed(kind, s_screens, s_screensBefore) || !SquadTableScreens.TryScreenOf(kind, out Screen screen))
            {
                continue;
            }

            bool on = s_screens.IsOn(screen);
            if (!s_conditionSwitched)
            {
                ApplyScreen(kind, screen, on, SquadFeature.Condition);
            }

            if (!s_jadednessSwitched)
            {
                ApplyScreen(kind, screen, on, SquadFeature.Jadedness);
            }
        }
    }

    private static void ApplyScreen(SquadTableKind kind, Screen screen, bool on, SquadFeature feature)
    {
        if (!SquadTables.IsApplied(feature))
        {
            return;
        }

        SquadTables.ResetCounts();
        if (!on)
        {
            SquadTables.ForgetBinds(kind, feature);
        }

        SquadTables.ApplyKind(kind, feature);
        int failed = SquadTables.Failed;
        int removed = SquadTables.Removed;
        if (!on)
        {
            removed += SquadTables.RemoveKind(kind, feature, ref failed);
        }
        else if (!SquadTables.AnySeen)
        {
            // No squad table seen since the install: one on screen may have made its cells before.
            s_panelWalkNeeded = true;
        }

        string id = SquadFeatures.Id(feature);
        Plugin.L.LogInfo(on
            ? SquadScreenLines.CellsOn(id, screen, SquadTables.Visits, failed)
            : SquadScreenLines.CellsOff(id, screen, removed, failed));
    }

    // General.DebugLog: the running counters, once per settings check while it is on.
    private static void LogCounts()
    {
        Plugin.L.LogInfo(DebugLines.Counts(
            DebugFeature,
            ("tables", SquadTables.Count),
            ("ignored", SquadTables.IgnoredCount),
            ("texts", SquadLinks.Count),
            ("pending", SquadTables.PendingCount),
            ("missing", SquadTables.Missing),
            ("last walk failed", SquadTables.Failed)));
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
            ? $"T7UI {id} switched on live: {LogText.Count(SquadTables.Visits, "cell visit")}, {LogText.Count(SquadTables.Added, "text")} added, {SquadTables.Bound} bound at once"
            : $"T7UI {id} switched off live: {LogText.Count(SquadTables.Visits, "cell visit")}, {LogText.Count(removed, "text")} removed");
        if (failed > 0)
        {
            Plugin.L.LogWarning($"T7UI {id} could not set {LogText.Count(failed, "cell")}; {LogText.OneOrMany(failed, "it changes when its table is rebuilt", "they change when their table is rebuilt")}");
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
            Plugin.L.LogInfo($"T7UI squad-cells colours updated: {LogText.Count(recoloured, "shown number")} recoloured");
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
            ? $"T7UI squad-cells open screens walked: {LogText.Count(count, "table")} checked, {LogText.Count(tables, "squad and tactics table")} found; {failed} failed"
            : $"T7UI squad-cells open screens walked: {LogText.Count(count, "table")} checked, {LogText.Count(tables, "squad and tactics table")} found");
    }

    private static void WalkQueued()
    {
        SquadTables.ResetCounts();
        SquadTables.WalkQueued();
        if (SquadTables.Failed > 0 && !s_attachFailedLogged)
        {
            s_attachFailedLogged = true;
            Plugin.L.LogWarning($"T7UI squad-cells could not set {LogText.Count(SquadTables.Failed, "cell")} of tables that came back on screen; {LogText.OneOrMany(SquadTables.Failed, "it changes when its table is rebuilt", "they change when their table is rebuilt")}");
        }
    }
}
