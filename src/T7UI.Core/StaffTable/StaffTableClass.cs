// SPDX-License-Identifier: GPL-3.0-only
namespace T7UI.Core.StaffTable;

/// <summary>
/// Tells staff search tables from other staff tables by the table's list binding path, a name
/// the game's templates define (REQ-STAFF-03, REQ-STAFF-04). Staff search, its tile and the staff
/// shortlist bind a list that ends with personsearch.PersonList; club staff, job applicants and
/// the recruitment dialogs bind other lists.
/// </summary>
public static class StaffTableClass
{
    /// <summary>The end of every staff search list path, without regard to case.</summary>
    public const string SearchListSuffix = "personsearch.personlist";

    /// <summary>True when the list path belongs to staff search.</summary>
    public static bool IsStaffSearchList(string? listPath)
    {
        return !string.IsNullOrEmpty(listPath) && listPath.EndsWith(SearchListSuffix, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>The feature a staff table with this list path belongs to.</summary>
    public static StaffFeature FeatureOf(string? listPath)
    {
        return IsStaffSearchList(listPath) ? StaffFeature.Search : StaffFeature.Numbers;
    }
}
