// SPDX-License-Identifier: GPL-3.0-only
namespace T7UI.Core.StaffTable;

/// <summary>
/// The staff table columns whose cell turns a staff attribute into a word (REQ-STAFF-04). The ids
/// are the game's own column ids from its table factories on 27.1.1: every column that uses the
/// word cell NonPlayerAttributeTableCell, in NonPlayerTableFactory (22) and
/// RecruitmentFocusStaffTableFactory (5). The matching "-number" columns already show numbers and
/// are not listed. Column ids are anchors by name and never shown to the user, so no game
/// language matters here.
/// </summary>
public static class StaffWordColumns
{
    private static readonly HashSet<string> Ids = new(StringComparer.OrdinalIgnoreCase)
    {
        // NonPlayerTableFactory: coaching.
        "attackingcoachingattribute",
        "defendingcoachingattribute",
        "fitnesscoachingattribute",
        "goalkeepingcoachingattribute",
        "possessioncoachingattribute",
        "technicalcoachingattribute",
        "tacticalcoachingattribute",
        "setpiecescoachingattribute",
        "workingwithyoungstersattribute",

        // NonPlayerTableFactory: mental.
        "adaptabilityattribute",
        "authorityattribute",
        "determinationattribute",
        "motivatingattribute",
        "peoplemanagementattribute",

        // NonPlayerTableFactory: knowledge.
        "analysingdataattribute",
        "judgingplayerabilityattribute",
        "judgingplayerpotentialattribute",
        "judgingstaffabilityattribute",
        "negotiatingattribute",
        "tacticalknowledgeattribute",

        // NonPlayerTableFactory: medical.
        "physiotherapyattribute",
        "sportsscienceattribute",

        // RecruitmentFocusStaffTableFactory.
        "adaptability",
        "analysingdata",
        "judgeability",
        "judgepotential",
        "tacticalknowledge",
    };

    /// <summary>How many column ids are known.</summary>
    public static int Count => Ids.Count;

    /// <summary>True when the column shows a staff attribute as a word.</summary>
    public static bool Contains(string? columnId)
    {
        return !string.IsNullOrEmpty(columnId) && Ids.Contains(columnId);
    }
}
