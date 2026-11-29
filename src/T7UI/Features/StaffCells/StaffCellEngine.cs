// SPDX-License-Identifier: GPL-3.0-only
using HarmonyLib;

using T7UI.Core;
using T7UI.Core.Settings;
using T7UI.Core.StaffTable;
using T7UI.Guard;
using T7UI.Settings;

namespace T7UI.Features.StaffCells;

/// <summary>
/// The shared engine of the staff-numbers and staff-search features (REQ-STAFF-01 to
/// REQ-STAFF-04, REQ-STAFF-06, decision D-016). Staff word cells are pointed at the game's own
/// number binding, so the game binds, updates and recycles the number itself: the profile-style
/// cells when they bind, the table word cells when their table creates them, and the scout and
/// data-table cells where their anchors resolve. A guard on the game's value callback keeps the
/// game's own word for any value that is not a whole number from 1 to 20, and gives a shown
/// number its preset colour where one is in use (REQ-COL-02). Switch, screen switch and colour
/// changes apply live with one bounded walk per change (REQ-SET-02, REQ-SET-04). Main thread only.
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
    private const string ScreensTool = "staff-cells-screens";
    private const string ColoursTool = "staff-cells-colours";
    private const string RecolourAttachTool = "staff-cells-colours-attach";
    private const string RewalkTool = "staff-cells-rewalk";

    // The screens of the cells outside tables, from the same Core rule its tests cover (REQ-SET-04).
    private static readonly Screen ProfileScreen = StaffScreens.ForLooseCell(StaffCellShape.Profile);
    private static readonly Screen ScoutScreen = StaffScreens.ForLooseCell(StaffCellShape.Scout);

    // Made once: a method group makes a new delegate on every use in C# 10.
    private static readonly Action RemoveNumbersBody = static () => ApplyFeature(StaffFeature.Numbers, on: false);
    private static readonly Action RemoveSearchBody = static () => ApplyFeature(StaffFeature.Search, on: false);
    private static readonly Action NumbersOnBody = static () => ApplyFeature(StaffFeature.Numbers, on: true);
    private static readonly Action SearchOnBody = static () => ApplyFeature(StaffFeature.Search, on: true);
    private static readonly Action NumbersScreensBody = static () => ApplyScreens(StaffFeature.Numbers);
    private static readonly Action SearchScreensBody = static () => ApplyScreens(StaffFeature.Search);
    private static readonly Action ColoursBody = UpdateColours;
    private static readonly Action PendingBody = StaffValueGuard.RestorePending;
    private static readonly Action AttachWalkBody = StaffTables.WalkQueued;
    private static readonly Action RecolourAttachBody = StaffTables.RecolourQueuedTables;
    private static readonly Action RewalkBody = RewalkPanels;

    private static bool s_routesLogged;

    // The Screens snapshot the cells follow, and the one before the change being applied.
    private static ScreenSwitches s_screens = ScreenSwitches.AllOn;
    private static ScreenSwitches s_screensBefore = ScreenSwitches.AllOn;

    // The settings version of the last debug counts line.
    private static int s_countsVersion = int.MinValue;

    /// <summary>True once Install succeeded; every patch body returns at once before that.</summary>
    internal static bool IsReady { get; private set; }

    /// <summary>Every cell switched to a number, for the value guard's single lookup.</summary>
    internal static StaffCellBook Book { get; } = new(MaxLooseCells, MaxCellsPerTable);

    /// <summary>The state each feature was last applied in.</summary>
    internal static StaffSwitches Switches { get; private set; } = new(numbersOn: false, searchOn: false);

    /// <summary>True while the profile cells show numbers: staff-numbers applied and the StaffProfile screen on.</summary>
    internal static bool ProfileOn => Switches.IsApplied(StaffFeature.Numbers) && T7UISettings.ScreenOn(ProfileScreen);

    /// <summary>True while the scout cells show numbers: staff-numbers applied and the StaffRecruitment screen on.</summary>
    internal static bool ScoutOn => Switches.IsApplied(StaffFeature.Numbers) && T7UISettings.ScreenOn(ScoutScreen);

    /// <summary>True while the table's cells show numbers: its feature applied and its screen on (REQ-SET-04).</summary>
    internal static bool IsOnFor(StaffTableState state)
    {
        return Switches.IsApplied(state.Feature) && T7UISettings.ScreenOn(state.Screen);
    }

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

            // The colours too: the first value can arrive as soon as the patches are in.
            _ = StaffColours.Refresh();
            string? reason = StaffCellPatches.Install(harmony);
            if (reason is not null)
            {
                return LogText.OneLine(reason);
            }

            Switches = new StaffSwitches(FeatureTable.IsOn(FeatureTable.StaffNumbers), FeatureTable.IsOn(FeatureTable.StaffSearch));
            s_screens = T7UISettings.Screens;
            s_screensBefore = s_screens;
            IsReady = true;
            Plugin.L.LogInfo(StaffCellLines.Installed(StaffTables.DataTables, StaffLooseCells.ScoutCells));
            return null;
        }
        catch (Exception ex)
        {
            if (T7UISettings.DebugLogOn)
            {
                Plugin.L.LogInfo(DebugLines.InstallDetail(StaffCellLines.EngineId, ex.ToString()));
            }

            return LogText.OneLine(ex.GetType().Name + ": " + ex.Message);
        }
    }

    /// <summary>
    /// Main thread, every frame, inside SafeHook.RunTool. Gives waiting cells their word binding
    /// back, applies switch, screen switch and colour changes live and sets the cells of tables
    /// that came back on screen; otherwise it only compares two switches, one screen snapshot and
    /// one settings version.
    /// </summary>
    internal static void Tick()
    {
        if (!IsReady)
        {
            return;
        }

        if (StaffTools.HasPending)
        {
            StaffTools.ReportPending();
        }

        if (StaffValueGuard.HasPending)
        {
            _ = StaffTools.Run(PendingTool, PendingBody);
        }

        if (StaffLooseCells.RewalkNeeded)
        {
            _ = StaffTools.Run(RewalkTool, RewalkBody, FeatureTable.StaffNumbers);
        }

        StaffWordSource.TickLookup(Book.Count > 0);
        ScreenSwitches now = T7UISettings.Screens;
        s_screensBefore = s_screens;
        s_screens = now;
        bool numbersWalked = Update(StaffFeature.Numbers);
        bool searchWalked = Update(StaffFeature.Search);
        if (now != s_screensBefore)
        {
            UpdateScreens(StaffFeature.Numbers, numbersWalked);
            UpdateScreens(StaffFeature.Search, searchWalked);
        }

        if (!StaffColours.IsCurrent)
        {
            _ = StaffTools.Run(ColoursTool, ColoursBody);
        }

        if (StaffTables.HasQueued)
        {
            _ = StaffTools.Run(AttachWalkTool, AttachWalkBody);
        }

        // After the attach walk, which already bound again the tables it walked.
        if (StaffTables.HasRecolourQueued)
        {
            _ = StaffTools.Run(RecolourAttachTool, RecolourAttachBody);
        }

        if (StaffColourLinks.IsFull)
        {
            StaffColourLinks.TickFull();
        }

        if (StaffTools.HasPending)
        {
            StaffTools.ReportPending();
        }

        LogCountsIfDue();
    }

    // After the book forgot every loose cell to make room (its limit), the profile and scout
    // cells still on screen are found again by one walk of the live panels, so the value guard
    // sees each of them before its next value and a 0 never shows. Runs as a tool at the frame step.
    private static void RewalkPanels()
    {
        StaffLooseCells.RewalkNeeded = false;
        bool profileOn = ProfileOn;
        bool scoutOn = ScoutOn;
        if (profileOn || scoutOn)
        {
            _ = StaffPanels.Apply(profileOn, scoutOn, visitProfile: profileOn, visitScout: scoutOn);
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
                _ = StaffTools.Run(RestoreTool, feature == StaffFeature.Search ? RemoveSearchBody : RemoveNumbersBody, StaffFeatures.Id(feature));
            }
        }
        catch (Exception)
        {
            // The feature is already off; a failed removal must not reach game code.
        }
    }

    // True when the feature's switch changed and its walk ran. A screen switch change that came
    // with it is then already applied, and its per-screen lines are written here.
    private static bool Update(StaffFeature feature)
    {
        string id = StaffFeatures.Id(feature);
        SwitchChange change = Switches.Update(feature, FeatureTable.IsOn(id));
        if (change == SwitchChange.None)
        {
            return false;
        }

        bool on = change == SwitchChange.TurnedOn;
        if (on)
        {
            StaffValueGuard.ResetOk(feature);
        }

        Action body = feature == StaffFeature.Search
            ? (on ? SearchOnBody : RemoveSearchBody)
            : (on ? NumbersOnBody : RemoveNumbersBody);
        if (StaffTools.Run(on ? ApplyTool : RestoreTool, body, id) && s_screens.ChangedFor(id, s_screensBefore))
        {
            LogScreenLines(feature, on);
        }

        return true;
    }

    // A screen switch change of a feature that stays on: one bounded walk of the changed screens.
    private static void UpdateScreens(StaffFeature feature, bool walked)
    {
        if (walked || !Switches.IsApplied(feature) || !s_screens.ChangedFor(StaffFeatures.Id(feature), s_screensBefore))
        {
            return;
        }

        _ = StaffTools.Run(ScreensTool, feature == StaffFeature.Search ? SearchScreensBody : NumbersScreensBody, StaffFeatures.Id(feature));
    }

    // One bounded walk: the feature's tracked tables, and for staff-numbers the live panels' profile
    // and scout cells. Runs as a tool, so the forced-error switch only throws in game methods (D-017).
    private static void ApplyFeature(StaffFeature feature, bool on)
    {
        if (!on)
        {
            StaffValueGuard.ClearPending();
        }

        Array.Clear(StaffTables.ScreenCells, 0, StaffTables.ScreenCells.Length);
        int columnCells = 0;
        int rowCells = 0;
        StaffTables.Failed = 0;
        StaffTables.Apply(feature, on, ref columnCells, ref rowCells);
        int texts = 0;
        int panelFailures = 0;
        if (feature == StaffFeature.Numbers && (on || StaffLooseCells.AnyChanged))
        {
            StaffLooseCells.ForgetChecks();
            texts = StaffPanels.Apply(on && T7UISettings.ScreenOn(ProfileScreen), on && T7UISettings.ScreenOn(ScoutScreen));
            AddPanelCells();
            panelFailures = StaffPanels.Failed;
        }

        if (!on)
        {
            _ = Book.RemoveLooseOf(feature);
            StaffColourLinks.ForgetFeature(feature);
            if (!s_routesLogged && T7UISettings.DebugLogOn && (columnCells > 0 || rowCells > 0))
            {
                s_routesLogged = true;
                Plugin.L.LogInfo(StaffCellLines.RestoreRoutes(columnCells, rowCells));
            }
        }

        Plugin.L.LogInfo($"T7UI {StaffFeatures.Id(feature)} switched {(on ? "on" : "off")} live: {columnCells + rowCells} table cell visits, {texts} profile or scout texts");
        LogFailed(feature, StaffTables.Failed + panelFailures);
    }

    // Only the tables and loose cells of the screens that changed; the feature stays on.
    private static void ApplyScreens(StaffFeature feature)
    {
        ScreenSwitches now = s_screens;
        ScreenSwitches before = s_screensBefore;
        Array.Clear(StaffTables.ScreenCells, 0, StaffTables.ScreenCells.Length);
        int columnCells = 0;
        int rowCells = 0;
        StaffTables.Failed = 0;
        StaffTables.ApplyScreens(feature, featureOn: true, now, before, ref columnCells, ref rowCells);
        int panelFailures = 0;
        if (feature == StaffFeature.Numbers)
        {
            bool visitProfile = now.Changed(ProfileScreen, before);
            bool visitScout = now.Changed(ScoutScreen, before);
            bool turnsOn = (visitProfile && now.IsOn(ProfileScreen)) || (visitScout && now.IsOn(ScoutScreen));
            if ((visitProfile || visitScout) && (turnsOn || StaffLooseCells.AnyChanged))
            {
                StaffLooseCells.ForgetChecks();
                _ = StaffPanels.Apply(now.IsOn(ProfileScreen), now.IsOn(ScoutScreen), visitProfile, visitScout);
                AddPanelCells();
                panelFailures = StaffPanels.Failed;
            }
        }

        LogScreenLines(feature, featureOn: true);
        LogFailed(feature, StaffTables.Failed + panelFailures);
    }

    private static void AddPanelCells()
    {
        StaffTables.ScreenCells[(int)ProfileScreen] += StaffPanels.ProfileTexts;
        StaffTables.ScreenCells[(int)ScoutScreen] += StaffPanels.ScoutTexts;
    }

    // One line per changed screen of the feature. A screen switched on while the feature is off
    // changes nothing on screen, so it has no line.
    private static void LogScreenLines(StaffFeature feature, bool featureOn)
    {
        string id = StaffFeatures.Id(feature);
        IReadOnlyList<Screen> screens = ScreenCatalogue.ScreensFor(id);
        for (int i = 0; i < screens.Count; i++)
        {
            Screen screen = screens[i];
            if (!s_screens.Changed(screen, s_screensBefore))
            {
                continue;
            }

            bool on = s_screens.IsOn(screen);
            if (on && !featureOn)
            {
                continue;
            }

            Plugin.L.LogInfo(StaffCellLines.ScreenSwitched(id, ScreenCatalogue.Key(screen), on, StaffTables.ScreenCells[(int)screen]));
        }
    }

    private static void LogFailed(StaffFeature feature, int failed)
    {
        if (failed > 0)
        {
            Plugin.L.LogWarning($"T7UI {StaffFeatures.Id(feature)} could not set {LogText.Count(failed, "cell")}; {LogText.OneOrMany(failed, "it changes at its next bind or table rebuild", "they change at their next bind or table rebuild")}");
        }
    }

    // A preset or override change: shown numbers take their new colours once. When colours start
    // from the game's own, no number has a link yet, so the shown ones are bound again once and
    // take their colour as their value arrives.
    private static void UpdateColours()
    {
        bool wasActive = StaffColours.Active;
        if (!StaffColours.Refresh())
        {
            return;
        }

        int recoloured = StaffColourLinks.Recolour();
        if (StaffColours.Active && !wasActive && Book.Count > 0)
        {
            recoloured += RebindShown();
        }

        Plugin.L.LogInfo(StaffCellLines.ColoursUpdated(recoloured));
    }

    // The switch-on walk of each applied feature, binding every number cell it finds again.
    private static int RebindShown()
    {
        StaffColours.RebindWalk = true;
        StaffColours.Rebound = 0;
        try
        {
            int columnCells = 0;
            int rowCells = 0;
            if (Switches.IsApplied(StaffFeature.Numbers))
            {
                StaffTables.Apply(StaffFeature.Numbers, on: true, ref columnCells, ref rowCells);
            }

            if (Switches.IsApplied(StaffFeature.Search))
            {
                StaffTables.Apply(StaffFeature.Search, on: true, ref columnCells, ref rowCells);
            }

            if (ProfileOn)
            {
                _ = StaffPanels.Apply(profileOn: true, scoutOn: ScoutOn, visitProfile: true, visitScout: false);
            }
        }
        finally
        {
            StaffColours.RebindWalk = false;
        }

        return StaffColours.Rebound;
    }

    // While DebugLog is on: one snapshot of the counters after each settings check, never per frame.
    private static void LogCountsIfDue()
    {
        if (!T7UISettings.DebugLogOn || s_countsVersion == T7UISettings.Version)
        {
            return;
        }

        s_countsVersion = T7UISettings.Version;
        Plugin.L.LogInfo(DebugLines.Counts(
            StaffCellLines.EngineId,
            ("tables", StaffTables.Count),
            ("cells", Book.Count),
            ("loose cells", Book.LooseCount),
            ("pending", StaffValueGuard.PendingCount),
            ("cells failed", StaffTables.Failed),
            ("tables failed", StaffTables.FailedTables),
            ("coloured numbers", StaffColourLinks.Count),
            ("colour clears failed", StaffColourLinks.Failed)));
    }
}
