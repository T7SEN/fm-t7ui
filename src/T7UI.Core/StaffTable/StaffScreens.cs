// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core.Settings;

namespace T7UI.Core.StaffTable;

/// <summary>
/// Which per-screen switch (REQ-SET-04) gates a staff table or a staff cell outside tables. A
/// table is placed once, when it is first tracked, from its list binding path and its factory
/// name, both names the game's templates define; never per row. Staff search, its tile and the
/// staff shortlist (a list path ending personsearch.PersonList) are StaffSearch. The recruitment
/// focus scouts and analysts dialog and job applicants are StaffRecruitment. The new career
/// manager creation and persona tables are ManagerCreation. Every other staff table is ClubStaff.
/// Profile-style cells are StaffProfile and scout assignment cells StaffRecruitment.
/// </summary>
public static class StaffScreens
{
    /// <summary>The recruitment focus dialog's scouts list.</summary>
    public const string ScoutsList = "Team.TeamContainer.Scouts";

    /// <summary>The recruitment focus dialog's analysts list.</summary>
    public const string AnalystsList = "Team.TeamContainer.Analysts";

    /// <summary>The job applicants list (JobAdvertResponseBlock).</summary>
    public const string ApplicantsList = "applicants";

    /// <summary>The manager creation and persona coaching list; uimanager.CoachingAttributes ends with it too.</summary>
    public const string CoachingList = "coachingAttributes";

    /// <summary>The factory of the recruitment focus staff tables.</summary>
    public const string RecruitmentFactory = "RecruitmentFocusStaffTableFactory";

    /// <summary>The factory of the manager creation coaching table.</summary>
    public const string CoachingFactory = "CoachingAttributesDataTableFactory";

    /// <summary>The factory of the manager creation mental table.</summary>
    public const string MentalFactory = "MentalAttributesDataTableFactory";

    /// <summary>The screen of a staff table with this list path and factory name; either may be null.</summary>
    public static Screen ForTable(string? listPath, string? factory)
    {
        if (StaffTableClass.IsStaffSearchList(listPath))
        {
            return Screen.StaffSearch;
        }

        if (EndsWithPart(listPath, ScoutsList)
            || EndsWithPart(listPath, AnalystsList)
            || EndsWithPart(listPath, ApplicantsList)
            || string.Equals(factory, RecruitmentFactory, StringComparison.Ordinal))
        {
            return Screen.StaffRecruitment;
        }

        if (EndsWithPart(listPath, CoachingList)
            || string.Equals(factory, CoachingFactory, StringComparison.Ordinal)
            || string.Equals(factory, MentalFactory, StringComparison.Ordinal))
        {
            return Screen.ManagerCreation;
        }

        return Screen.ClubStaff;
    }

    /// <summary>The screen of a staff cell outside tables: scout cells are StaffRecruitment, every other shape StaffProfile.</summary>
    public static Screen ForLooseCell(StaffCellShape shape)
    {
        return shape == StaffCellShape.Scout ? Screen.StaffRecruitment : Screen.StaffProfile;
    }

    // True when the path is the part itself or ends with "." and the part, without regard to case,
    // so "uimanager.CoachingAttributes" matches "coachingAttributes" but "JobApplicants" does not
    // match "applicants".
    private static bool EndsWithPart(string? path, string part)
    {
        if (string.IsNullOrEmpty(path) || !path.EndsWith(part, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        int start = path.Length - part.Length;
        return start == 0 || path[start - 1] == '.';
    }
}
