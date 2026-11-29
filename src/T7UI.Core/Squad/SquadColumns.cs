// SPDX-License-Identifier: GPL-3.0-only
namespace T7UI.Core.Squad;

/// <summary>
/// The anchors of the squad features, all names from the game's own templates (recon 2026-11-27,
/// p4-tables): which list binding makes a table a squad or tactics table, which columns T7UI
/// changes in each (by column id and cell template name), the feature each change belongs to,
/// and the binding path the added text uses inside each cell (the same path the game's own icon
/// or tooltip uses in that cell). The cell template name keeps the in-match Tactics tables, whose
/// columns have the same ids but other cells, as the game shows them.
/// </summary>
public static class SquadColumns
{
    /// <summary>The Squad table's list binding path.</summary>
    public const string SquadListPath = "team.FilteredPlayers";

    /// <summary>The Tactics table's list binding path (outside and during a match).</summary>
    public const string TacticsListPath = "Tactic.FilteredPlayers";

    /// <summary>The Condition icon cell (Squad condition-icon columns, Tactics condition-icon).</summary>
    public const string ConditionIconCell = "PlayerConditionIconCell";

    /// <summary>The Tactics condition column's cell, which holds a PlayerConditionIconCell.</summary>
    public const string ConditionCell = "PlayerConditionCell";

    /// <summary>The Match Sharpness icon cell.</summary>
    public const string SharpnessCell = "PlayerSharpnessCell";

    /// <summary>The Fatigue icon cell.</summary>
    public const string FatigueIconCell = "PlayerFatigueIconCell";

    /// <summary>The icon-only Morale cell.</summary>
    public const string MoraleIconOnlyCell = "PlayerMoraleCellNoText";

    /// <summary>The Morale cell with the icon and the game's word.</summary>
    public const string MoraleCell = "PlayerMoraleCell";

    /// <summary>The in-match Condition cell, kept as the game shows it (D-046).</summary>
    public const string ConditionCellInMatch = "PlayerConditionCellInMatch";

    /// <summary>The in-match Match Sharpness cell, kept as the game shows it (D-046).</summary>
    public const string SharpnessCellInMatch = "PlayerSharpnessCellInMatch";

    // The asset GUID of each cell template, as the game's table factories reference it (recon
    // 2026-11-27, p4-tables findings T3). In game the column's template is not loaded into the
    // column's own data, but its asset reference keeps the GUID (P4 round 1, D-050).
    private static readonly KeyValuePair<string, string>[] TemplateGuids =
    {
        new("16f0f04a90621324cb8e16dcf53d5b90", ConditionIconCell),
        new("4873fa63429f48944abf1edead6c87a4", ConditionCell),
        new("975b939baf439c944abc1b0be94bfc76", SharpnessCell),
        new("b0a5806ef2615c8409ca74990b208f56", FatigueIconCell),
        new("84bb19cb8c00bea4c891811983c599eb", MoraleIconOnlyCell),
        new("3f2c525b13fc1f141891bf0603e05b1d", MoraleCell),
        new("0b4d086f969956c4c8812728e7a7c80a", ConditionCellInMatch),
        new("f20ba73fbe140bc4783510caf3c264d7", SharpnessCellInMatch),
    };

    /// <summary>
    /// The cell template name for a cell template's asset GUID (32 hex digits, compared ignoring
    /// case), for the templates the squad features know: the six they change and the two in-match
    /// cells they leave alone. Null for null, empty or any other GUID. No allocation.
    /// </summary>
    public static string? TemplateOfGuid(string? assetGuid)
    {
        if (string.IsNullOrEmpty(assetGuid))
        {
            return null;
        }

        foreach (KeyValuePair<string, string> pair in TemplateGuids)
        {
            if (string.Equals(pair.Key, assetGuid, StringComparison.OrdinalIgnoreCase))
            {
                return pair.Value;
            }
        }

        return null;
    }

    /// <summary>
    /// The kind of table bound to this list path: Squad for team.FilteredPlayers, Tactics for
    /// Tactic.FilteredPlayers, compared ignoring case (the game's paths are case-insensitive);
    /// None for null, empty or any other path.
    /// </summary>
    public static SquadTableKind TableKindOf(string? listPath)
    {
        if (string.Equals(listPath, SquadListPath, StringComparison.OrdinalIgnoreCase))
        {
            return SquadTableKind.Squad;
        }

        return string.Equals(listPath, TacticsListPath, StringComparison.OrdinalIgnoreCase)
            ? SquadTableKind.Tactics
            : SquadTableKind.None;
    }

    /// <summary>
    /// What T7UI adds to cells of this column in this kind of table, given the column id (ordinal)
    /// and the name of the column's cell template (ordinal). Squad: condition-icon and
    /// condition-icon-large with PlayerConditionIconCell are Condition; match-sharpness and
    /// match-sharpness-large with PlayerSharpnessCell are Sharpness; fatigue-icon and
    /// fatigue-icon-large with PlayerFatigueIconCell are Fatigue; morale-icon-only with
    /// PlayerMoraleCellNoText is MoraleWord; morale with PlayerMoraleCell is MoraleIcon (D-051).
    /// Tactics: condition with PlayerConditionCell and condition-icon with PlayerConditionIconCell
    /// are Condition; sharpness and match-sharpness with PlayerSharpnessCell are Sharpness;
    /// fatigue-icon with PlayerFatigueIconCell is Fatigue; morale-icon-only with
    /// PlayerMoraleCellNoText is MoraleWord; morale with PlayerMoraleCell is MoraleIcon. Any other
    /// pair (an in-match cell such as PlayerConditionCellInMatch, a null template), null and table
    /// kind None give None.
    /// </summary>
    public static SquadCellKind CellKindOf(SquadTableKind table, string? columnId, string? cellTemplate)
    {
        // Runs once per column when a table is seen; switch and == compare ordinally without allocating.
        if (columnId is null || cellTemplate is null)
        {
            return SquadCellKind.None;
        }

        return table switch
        {
            SquadTableKind.Squad => SquadKindOf(columnId, cellTemplate),
            SquadTableKind.Tactics => TacticsKindOf(columnId, cellTemplate),
            _ => SquadCellKind.None,
        };
    }

    /// <summary>Condition, Sharpness, MoraleWord and MoraleIcon belong to SquadFeature.Condition; Fatigue to SquadFeature.Jadedness. Throws ArgumentOutOfRangeException for None.</summary>
    public static SquadFeature FeatureOf(SquadCellKind kind)
    {
        return kind switch
        {
            SquadCellKind.Condition or SquadCellKind.Sharpness or SquadCellKind.MoraleWord or SquadCellKind.MoraleIcon => SquadFeature.Condition,
            SquadCellKind.Fatigue => SquadFeature.Jadedness,
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "The kind has no feature."),
        };
    }

    /// <summary>
    /// The Direct binding path of the text T7UI adds to a cell of this kind, the path the game's
    /// own element in that cell binds: Condition "player.Condition" (PlayerConditionIconCell's
    /// icon), Sharpness "binding.Sharpness" (PlayerSharpnessCell's icon), Fatigue "binding"
    /// (PlayerFatigueIconCell, whose column maps binding to the player's fatigue), MoraleWord
    /// "binding.MoraleString" (PlayerMoraleCellNoText's tooltip). Throws ArgumentOutOfRangeException for None.
    /// </summary>
    public static string TextPath(SquadCellKind kind)
    {
        return kind switch
        {
            SquadCellKind.Condition => "player.Condition",
            SquadCellKind.Sharpness => "binding.Sharpness",
            SquadCellKind.Fatigue => "binding",
            SquadCellKind.MoraleWord or SquadCellKind.MoraleIcon => "binding.MoraleString",
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "The kind has no text path."),
        };
    }

    /// <summary>True for the kinds whose value T7UI turns into text and colour (Condition, Sharpness, Fatigue); false for MoraleWord, whose text is the game's own word, and None.</summary>
    public static bool HasValueRule(SquadCellKind kind)
    {
        return kind is SquadCellKind.Condition or SquadCellKind.Sharpness or SquadCellKind.Fatigue;
    }

    /// <summary>
    /// True for the Morale kinds, whose game icon T7UI hides for as long as the feature is on,
    /// whatever the value (MoraleWord and MoraleIcon); the value kinds hide theirs only while a
    /// number shows. False for None.
    /// </summary>
    public static bool HidesIconAlways(SquadCellKind kind)
    {
        return kind is SquadCellKind.MoraleWord or SquadCellKind.MoraleIcon;
    }

    private static SquadCellKind SquadKindOf(string columnId, string cellTemplate)
    {
        return columnId switch
        {
            "condition-icon" or "condition-icon-large" => KindIf(cellTemplate, ConditionIconCell, SquadCellKind.Condition),
            "match-sharpness" or "match-sharpness-large" => KindIf(cellTemplate, SharpnessCell, SquadCellKind.Sharpness),
            "fatigue-icon" or "fatigue-icon-large" => KindIf(cellTemplate, FatigueIconCell, SquadCellKind.Fatigue),
            "morale-icon-only" => KindIf(cellTemplate, MoraleIconOnlyCell, SquadCellKind.MoraleWord),
            "morale" => KindIf(cellTemplate, MoraleCell, SquadCellKind.MoraleIcon),
            _ => SquadCellKind.None,
        };
    }

    private static SquadCellKind TacticsKindOf(string columnId, string cellTemplate)
    {
        // The in-match factory reuses condition and sharpness with other cells; the template check leaves them alone.
        return columnId switch
        {
            "condition" => KindIf(cellTemplate, ConditionCell, SquadCellKind.Condition),
            "condition-icon" => KindIf(cellTemplate, ConditionIconCell, SquadCellKind.Condition),
            "sharpness" or "match-sharpness" => KindIf(cellTemplate, SharpnessCell, SquadCellKind.Sharpness),
            "fatigue-icon" => KindIf(cellTemplate, FatigueIconCell, SquadCellKind.Fatigue),
            "morale-icon-only" => KindIf(cellTemplate, MoraleIconOnlyCell, SquadCellKind.MoraleWord),
            "morale" => KindIf(cellTemplate, MoraleCell, SquadCellKind.MoraleIcon),
            _ => SquadCellKind.None,
        };
    }

    private static SquadCellKind KindIf(string cellTemplate, string expected, SquadCellKind kind)
    {
        return string.Equals(cellTemplate, expected, StringComparison.Ordinal) ? kind : SquadCellKind.None;
    }
}
