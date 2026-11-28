// SPDX-License-Identifier: GPL-3.0-only
using System.Collections.ObjectModel;

using T7UI.Core.MatchTiles;
using T7UI.Core.MergedTechnicals;
using T7UI.Core.Squad;
using T7UI.Core.StaffTable;

namespace T7UI.Core.Settings;

/// <summary>
/// Every per-screen switch (REQ-SET-04): its settings key (the <see cref="Screen"/> member
/// name), the English comment written above it in t7sen.fm27.ui.cfg and the screens that gate
/// each feature. StaffProfile, StaffRecruitment, ClubStaff and ManagerCreation gate
/// staff-numbers; StaffSearch gates staff-search; SquadTable and TacticsTable gate
/// squad-condition (full headers included) and jadedness; PlayerProfile and PlayerTooltip gate
/// merged-technicals; MatchScreen gates match-tiles. The badge has no screen. Every list is
/// made once and is read-only, and a feature's bit mask is made from its list, so the two
/// cannot disagree.
/// </summary>
public static class ScreenCatalogue
{
    private static readonly string[] Keys =
    {
        nameof(Screen.StaffProfile),
        nameof(Screen.StaffSearch),
        nameof(Screen.StaffRecruitment),
        nameof(Screen.ClubStaff),
        nameof(Screen.ManagerCreation),
        nameof(Screen.SquadTable),
        nameof(Screen.TacticsTable),
        nameof(Screen.PlayerProfile),
        nameof(Screen.PlayerTooltip),
        nameof(Screen.MatchScreen),
    };

    private static readonly string[] Descriptions =
    {
        "Numbers on the staff profile, the staff hover card, My Profile and Training Coach Assignments.",
        "Numbers in staff search, the Staff Recruitment screen, the staff shortlist and the search filter levels.",
        "Numbers for recruitment focus scouts and analysts, job applicants and Scouting Assignments.",
        "Numbers in the club staff tables and other staff tables.",
        "Numbers on the new career manager creation and manager persona screens.",
        "Condition, Sharpness, Jadedness and full headers in the Squad table.",
        "Condition, Sharpness, Jadedness and full headers in the Tactics table and the pre-match team selection.",
        "The merged technical list on the player profile, in individual training and in the match player report.",
        "The merged technical list in the player attributes hover tooltip on every screen.",
        "Coloured Condition % in the squad bar of the live match screen.",
    };

    private static readonly ReadOnlyCollection<Screen> AllScreens = Array.AsReadOnly(new[]
    {
        Screen.StaffProfile,
        Screen.StaffSearch,
        Screen.StaffRecruitment,
        Screen.ClubStaff,
        Screen.ManagerCreation,
        Screen.SquadTable,
        Screen.TacticsTable,
        Screen.PlayerProfile,
        Screen.PlayerTooltip,
        Screen.MatchScreen,
    });

    // Declared after Keys: a group's mask reads Bit, which reads Keys, and static fields are set
    // in the order they are written.
    private static readonly ScreenGroup StaffNumbersScreens = new(
        Screen.StaffProfile,
        Screen.StaffRecruitment,
        Screen.ClubStaff,
        Screen.ManagerCreation);

    private static readonly ScreenGroup StaffSearchScreens = new(Screen.StaffSearch);
    private static readonly ScreenGroup SquadScreens = new(Screen.SquadTable, Screen.TacticsTable);
    private static readonly ScreenGroup MergedScreens = new(Screen.PlayerProfile, Screen.PlayerTooltip);
    private static readonly ScreenGroup MatchScreens = new(Screen.MatchScreen);
    private static readonly ReadOnlyCollection<Screen> NoScreens = Array.AsReadOnly(Array.Empty<Screen>());

    /// <summary>The ten screens in key order.</summary>
    public static IReadOnlyList<Screen> All => AllScreens;

    /// <summary>The settings key, the member name (for example "SquadTable"). Throws for a value that is not a defined screen.</summary>
    public static string Key(Screen screen)
    {
        return Keys[IndexOf(screen)];
    }

    /// <summary>The one-line English comment written above the key in the settings file.</summary>
    public static string Description(Screen screen)
    {
        return Descriptions[IndexOf(screen)];
    }

    /// <summary>The screens that gate the feature, in key order; empty for the badge and any unknown id.</summary>
    public static IReadOnlyList<Screen> ScreensFor(string featureId)
    {
        return GroupFor(featureId)?.Screens ?? NoScreens;
    }

    /// <summary>The bits of the feature's screens, bit n for the screen with value n; 0 for no screens.</summary>
    internal static int MaskFor(string featureId)
    {
        return GroupFor(featureId)?.Mask ?? 0;
    }

    /// <summary>The bit of one screen; 0 for a value that is not a defined screen.</summary>
    internal static int Bit(Screen screen)
    {
        int index = (int)screen;
        return index >= 0 && index < Keys.Length ? 1 << index : 0;
    }

    // The one place that says which screens gate which feature. A string switch, so the hot path
    // asks no dictionary and builds no list.
    private static ScreenGroup? GroupFor(string featureId)
    {
        return featureId switch
        {
            StaffFeatures.NumbersId => StaffNumbersScreens,
            StaffFeatures.SearchId => StaffSearchScreens,
            SquadFeatures.ConditionId or SquadFeatures.JadednessId => SquadScreens,
            MergedLines.FeatureId => MergedScreens,
            MatchTileLines.FeatureId => MatchScreens,
            _ => null,
        };
    }

    private static int IndexOf(Screen screen)
    {
        int index = (int)screen;
        if (index < 0 || index >= Keys.Length)
        {
            throw new ArgumentOutOfRangeException(nameof(screen), screen, null);
        }

        return index;
    }

    // One feature's screens, read-only and in key order, with their bits worked out once.
    private sealed class ScreenGroup
    {
        internal ScreenGroup(params Screen[] screens)
        {
            Screens = Array.AsReadOnly(screens);
            int mask = 0;
            for (int i = 0; i < screens.Length; i++)
            {
                mask |= Bit(screens[i]);
            }

            Mask = mask;
        }

        internal ReadOnlyCollection<Screen> Screens { get; }

        internal int Mask { get; }
    }
}
