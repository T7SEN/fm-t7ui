// SPDX-License-Identifier: GPL-3.0-only
namespace T7UI.Core.Settings;

/// <summary>
/// The per-screen switches of the Screens section (REQ-SET-04). The member name is the
/// settings key; <see cref="ScreenCatalogue"/> says what each covers and which features it gates.
/// The order is the order of the keys and of every list T7UI writes.
/// </summary>
public enum Screen
{
    /// <summary>The staff profile, the staff hover card, My Profile and Training Coach Assignments.</summary>
    StaffProfile,

    /// <summary>Staff search, the Staff Recruitment screen, the staff shortlist and the search filter levels.</summary>
    StaffSearch,

    /// <summary>Recruitment focus scouts and analysts, job applicants and Scouting Assignments.</summary>
    StaffRecruitment,

    /// <summary>Club staff tables and other staff tables.</summary>
    ClubStaff,

    /// <summary>New career manager creation and the manager persona screens.</summary>
    ManagerCreation,

    /// <summary>The Squad table.</summary>
    SquadTable,

    /// <summary>The Tactics table and the pre-match team selection.</summary>
    TacticsTable,

    /// <summary>The player profile, individual training and the match player report.</summary>
    PlayerProfile,

    /// <summary>The player attributes hover tooltip on every screen.</summary>
    PlayerTooltip,

    /// <summary>The live match squad bar.</summary>
    MatchScreen,
}
