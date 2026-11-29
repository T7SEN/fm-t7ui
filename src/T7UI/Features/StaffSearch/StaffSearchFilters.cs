// SPDX-License-Identifier: GPL-3.0-only
using HarmonyLib;

using T7UI.Core;
using T7UI.Core.Settings;
using T7UI.Core.StaffSearch;
using T7UI.Core.StaffTable;
using T7UI.Features.StaffCells;
using T7UI.Settings;

namespace T7UI.Features.StaffSearch;

/// <summary>
/// The staff search filters part of the staff-search feature (REQ-STAFF-05, decision of
/// 2026-11-26 "Number ranges"). FM27 offers a staff attribute level only as one of the game's 8
/// bands; each level in the filter editor's rule rows and Pick Attributes tab, in the selected
/// value and in the open list, shows the band's 1 to 20 range instead of its word. Display only:
/// the filter's selection, choices, events and stored value stay the game's (read only). Switch
/// and StaffSearch screen switch changes apply live both ways (REQ-SET-02, REQ-SET-04). Main
/// thread only.
/// </summary>
internal static class StaffSearchFilters
{
    // The settings version of the last debug counts line.
    private static int s_countsVersion = int.MinValue;

    private const string ApplyTool = "staff-filters-apply";
    private const string RestoreTool = "staff-filters-restore";
    private const string WordsTool = "staff-filters-words";

    // Made once: a method group makes a new delegate on every use in C# 10.
    private static readonly Action OnBody = SwitchOn;
    private static readonly Action OffBody = SwitchOff;
    private static readonly Action RemoveBody = static () => _ = Clear();
    private static readonly Action WordsBody = LoadWords;

    private static bool s_installed;

    /// <summary>True while ranges are shown: installed, switched on and not stopped by the fail-safe.</summary>
    internal static bool Active { get; private set; }

    /// <summary>
    /// Resolves every anchor by name and installs the patches. Never throws. Returns null when
    /// ready, otherwise a short reason; the caller then disables staff-search with it
    /// (REQ-CORE-05) and staff-numbers stays on.
    /// </summary>
    internal static string? Install(Harmony harmony)
    {
        if (s_installed)
        {
            return null;
        }

        try
        {
            string? reason = FilterPatches.Install(harmony);
            if (reason is not null)
            {
                return LogText.OneLine(reason);
            }

            s_installed = true;

            // Nothing can be tracked before the patches exist, so no walk is needed here.
            Active = IsWanted();
            Plugin.L.LogInfo(StaffFilterLines.Installed());
            return null;
        }
        catch (Exception ex)
        {
            if (T7UISettings.DebugLogOn)
            {
                Plugin.L.LogInfo(DebugLines.InstallDetail(StaffFeatures.SearchId, ex.ToString()));
            }

            return LogText.OneLine(ex.GetType().Name + ": " + ex.Message);
        }
    }

    /// <summary>
    /// Main thread, every frame, inside SafeHook.RunTool. Applies switch changes live; otherwise
    /// it compares one switch, and while level texts wait for the game's words it retries them.
    /// </summary>
    internal static void Tick()
    {
        if (!s_installed)
        {
            return;
        }

        LogCountsIfDue();
        bool on = IsWanted();
        if (on != Active)
        {
            _ = StaffTools.Run(on ? ApplyTool : RestoreTool, on ? OnBody : OffBody, FeatureTable.StaffSearch);
        }
        else if (Active && FilterLevelTexts.Count > 0 && !FilterLevelWords.Loaded)
        {
            _ = StaffTools.Run(WordsTool, WordsBody, FeatureTable.StaffSearch);
        }

        // A stopped filter tool switches staff-search off here, outside any game event.
        if (StaffTools.HasPending)
        {
            StaffTools.ReportPending();
        }
    }

    // The feature switch and its one screen; the filters sit in staff search only.
    private static bool IsWanted()
    {
        return FeatureTable.IsOn(FeatureTable.StaffSearch) && T7UISettings.ScreenOn(Screen.StaffSearch);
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
            StaffFeatures.SearchId,
            ("filters active", Active ? 1 : 0),
            ("level texts", FilterLevelTexts.Count),
            ("level words", FilterLevelWords.Loaded ? 1 : 0)));
    }

    /// <summary>
    /// After the fail-safe switched staff-search off: the game's words back on every tracked
    /// filter level. Never throws.
    /// </summary>
    internal static void Remove()
    {
        try
        {
            Active = false;
            _ = StaffTools.Run(RestoreTool, RemoveBody, FeatureTable.StaffSearch);
        }
        catch (Exception)
        {
            // The feature is already off; a failed removal must not reach game code.
        }
    }

    // One bounded walk finds the level dropdowns of an editor that is open now; the rest get
    // their ranges at their next bind.
    private static void SwitchOn()
    {
        Active = true;
        FilterLevelTexts.ResetOk();
        int texts = FilterPanels.Apply();
        Plugin.L.LogInfo(StaffFilterLines.SwitchedLive(true, texts));
    }

    private static void SwitchOff()
    {
        Active = false;
        int texts = Clear();
        Plugin.L.LogInfo(StaffFilterLines.SwitchedLive(false, texts));
    }

    private static int Clear()
    {
        FilterLevelWords.Forget();
        return FilterLevelTexts.RestoreAndClear();
    }

    private static void LoadWords()
    {
        if (FilterLevelWords.TryLoad())
        {
            FilterLevelTexts.ShowAll();
        }
    }
}
