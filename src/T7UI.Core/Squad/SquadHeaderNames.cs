// SPDX-License-Identifier: GPL-3.0-only
namespace T7UI.Core.Squad;

/// <summary>
/// Full column headers (REQ-SQUAD-05): for each column T7UI changes, the game's own translation id
/// of the column's full name, the name the game's column menu shows for that column (its
/// DisplayValue; recon 2026-11-27, p4-tables context-menus.txt and squad-header-ids.txt). T7UI
/// shows the game's translated text for that id, so every game language works; no English text
/// is in the code. The plugin logs the translated text once per column so the choice is checked
/// in game.
/// </summary>
public static class SquadHeaderNames
{
    // Menu ids, with the recon lines they come from (p4-tables, 2026-11-27).
    // In every Squad and Tactics column menu, under the same items: context-menus.txt Squad
    // collection lines 299, 306, 313, 314; international Squad lines 1314, 1321, 1328, 1329;
    // Tactics Overview lines 967, 969, 976, 977 (and the other Tactics collections). findings.md T5
    // line 155 lists the same four.

    /// <summary>The menu item that adds `match-sharpness`.</summary>
    private const int MatchSharpnessId = 13710;

    /// <summary>
    /// The menu item that adds `morale`; also the `morale` header id (squad-header-ids.txt line 26),
    /// shown rendered in game. Two Tactics top-level items also add `morale`, 26900 (Possession
    /// line 897) and 26890 (OverviewCollapsed line 1232), but differ by tab; 13695 is the one in
    /// every collection. No menu item adds `morale-icon-only` in any collection, so that column
    /// takes the same id.
    /// </summary>
    private const int MoraleId = 13695;

    /// <summary>
    /// "Condition" (seen in game, P4 round 1), used for every Condition column, Squad included:
    /// T7SEN chose it over the Squad column menu's "Overall Physical Condition" (13712), 2026-11-27.
    /// The Tactics top-level item that adds `condition`: context-menus.txt Overview line 1052, also
    /// OverviewCollapsed line 1230 and OverviewInMatch line 1616. Possession uses 26898 (line 895)
    /// and Both 26855 (line 743); Overview is the default tab.
    /// </summary>
    private const int TacticsConditionId = 26889;

    /// <summary>
    /// The Tactics top-level item that adds `sharpness`: context-menus.txt Overview line 1053, also
    /// OverviewCollapsed line 1231 and OverviewInMatch line 1617. Possession uses 26899 (line 896).
    /// </summary>
    private const int TacticsSharpnessId = 26856;

    /// <summary>
    /// The translation id of the full name for a column of this table kind, or null when T7UI
    /// leaves that header as the game shows it. The cell template must be the column's
    /// outside-match cell (the same pairs as SquadColumns.CellKindOf, plus the Squad `morale`
    /// column with PlayerMoraleCell); any other template, an in-match cell included, gives null.
    /// Squad: condition-icon and condition-icon-large 26889, match-sharpness and
    /// match-sharpness-large 13710, morale-icon-only and morale 13695. Tactics: condition 26889,
    /// condition-icon 26889, sharpness 26856, match-sharpness 13710, morale-icon-only 13695. The
    /// Fatigue columns keep the game's header (REQ-SQUAD-05 names Condition, Match Sharpness and
    /// Morale; the Fatigue column belongs to the jadedness feature), and so does the Tactics
    /// `morale` column, whose PlayerMoraleCell the in-match table uses too (D-046).
    /// </summary>
    public static int? FullNameId(SquadTableKind table, string? columnId, string? cellTemplate)
    {
        if (columnId is null || cellTemplate is null)
        {
            return null;
        }

        return table switch
        {
            SquadTableKind.Squad => SquadIdOf(columnId, cellTemplate),
            SquadTableKind.Tactics => TacticsIdOf(columnId, cellTemplate),
            _ => null,
        };
    }

    private static int? SquadIdOf(string columnId, string cellTemplate)
    {
        // The large columns are not in the menu; they show the same values as their small columns.
        return columnId switch
        {
            "condition-icon" or "condition-icon-large" => IdIf(cellTemplate, SquadColumns.ConditionIconCell, TacticsConditionId),
            "match-sharpness" or "match-sharpness-large" => IdIf(cellTemplate, SquadColumns.SharpnessCell, MatchSharpnessId),
            "morale-icon-only" => IdIf(cellTemplate, SquadColumns.MoraleIconOnlyCell, MoraleId),
            "morale" => IdIf(cellTemplate, SquadColumns.MoraleCell, MoraleId),
            _ => null,
        };
    }

    private static int? TacticsIdOf(string columnId, string cellTemplate)
    {
        return columnId switch
        {
            "condition" => IdIf(cellTemplate, SquadColumns.ConditionCell, TacticsConditionId),
            "condition-icon" => IdIf(cellTemplate, SquadColumns.ConditionIconCell, TacticsConditionId),
            "sharpness" => IdIf(cellTemplate, SquadColumns.SharpnessCell, TacticsSharpnessId),
            "match-sharpness" => IdIf(cellTemplate, SquadColumns.SharpnessCell, MatchSharpnessId),
            "morale-icon-only" => IdIf(cellTemplate, SquadColumns.MoraleIconOnlyCell, MoraleId),
            _ => null,
        };
    }

    /// <summary>
    /// True when a column of this id may get a full name in this kind of table, whatever its cell
    /// template: a cheap first test (ordinal, no allocation) before the cell template is read, so
    /// other columns never wait for a template. FullNameId still decides, with the template.
    /// </summary>
    public static bool IsCandidate(SquadTableKind table, string? columnId)
    {
        return table switch
        {
            SquadTableKind.Squad => columnId is "condition-icon" or "condition-icon-large" or "match-sharpness" or "match-sharpness-large" or "morale-icon-only" or "morale",
            SquadTableKind.Tactics => columnId is "condition" or "condition-icon" or "sharpness" or "match-sharpness" or "morale-icon-only",
            _ => false,
        };
    }

    private static int? IdIf(string cellTemplate, string expected, int id)
    {
        return string.Equals(cellTemplate, expected, StringComparison.Ordinal) ? id : null;
    }
}
