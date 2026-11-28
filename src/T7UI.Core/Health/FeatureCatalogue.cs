// SPDX-License-Identifier: GPL-3.0-only
using System.Collections.ObjectModel;

namespace T7UI.Core.Health;

/// <summary>
/// Every v1 feature with a switch in the Features section of the settings, in this order:
/// staff-numbers StaffNumbers, staff-search StaffSearch, squad-condition SquadCondition,
/// jadedness Jadedness, merged-technicals MergedTechnicals, match-tiles MatchTiles,
/// badge HealthBadge. Every switch defaults to true. A feature joins the feature table only in
/// the phase that builds it; its switch is in the settings from P2 (decision D-020).
/// </summary>
public static class FeatureCatalogue
{
    /// <summary>The id of the health badge, the only switchable feature built in P2.</summary>
    public const string Badge = "badge";

    // Read only, so a caller cannot change the shared list through a cast.
    private static readonly ReadOnlyCollection<CatalogueEntry> Entries = Array.AsReadOnly(new[]
    {
        new CatalogueEntry(
            "staff-numbers",
            "Staff numbers",
            "StaffNumbers",
            "Staff attributes as numbers (1 to 20) outside staff search: the staff profile, Coach Assignments, club staff and recruitment tables, Scouting Assignments, set-piece coaches and manager creation."),
        new CatalogueEntry(
            "staff-search",
            "Staff search numbers",
            "StaffSearch",
            "Staff attributes as numbers in staff search, in the result cells and the filters."),
        new CatalogueEntry(
            "squad-condition",
            "Squad condition",
            "SquadCondition",
            "Condition and Match Sharpness as coloured %, the game's injury icon for injured players, the game's Morale word without its icon, and full column headers in the Squad and Tactics tables."),
        new CatalogueEntry(
            "jadedness",
            "Jadedness",
            "Jadedness",
            "Jadedness as a number in the game's own Fatigue column of the Squad and Tactics tables (in the game's Reports, Injuries and Risk Assessment views, or added through the game's column menu)."),
        new CatalogueEntry(
            "merged-technicals",
            "Merged technicals",
            "MergedTechnicals",
            "Technical and Set Pieces as one alphabetical list for outfield players where the game shows both in one column, such as the player profile and the player hover tooltip (Tactics included)."),
        new CatalogueEntry(
            "match-tiles",
            "Match tiles",
            "MatchTiles",
            "The squad bar of the live match screen: coloured Condition % in place of the condition icon, in the expanded and the collapsed bar."),
        new CatalogueEntry(
            Badge,
            "Health badge",
            "HealthBadge",
            "The T7UI badge on the main menu and in the game's top bar. Click it to see which features work."),
    });

    /// <summary>The seven entries in the order above.</summary>
    public static IReadOnlyList<CatalogueEntry> Switchable => Entries;

    /// <summary>The entry with this id, or null.</summary>
    public static CatalogueEntry? Find(string id)
    {
        for (int i = 0; i < Entries.Count; i++)
        {
            if (string.Equals(Entries[i].Id, id, StringComparison.Ordinal))
            {
                return Entries[i];
            }
        }

        return null;
    }
}
