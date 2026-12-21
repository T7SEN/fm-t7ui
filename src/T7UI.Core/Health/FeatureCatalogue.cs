// SPDX-License-Identifier: GPL-3.0-only
using System.Collections.ObjectModel;

namespace T7UI.Core.Health;

/// <summary>
/// Every feature with a switch in the Features section of the settings, in this order:
/// squad-condition SquadCondition, jadedness Jadedness, merged-technicals MergedTechnicals,
/// match-tiles MatchTiles, team-fixtures TeamFixtures, badge HealthBadge. Every switch defaults to
/// true. A feature joins the feature table only in the phase that builds it; its switch is in the
/// settings as soon as its entry is here (decision D-020). staff-numbers and staff-search were
/// removed in 1.0.0-beta.2, because FM27 27.2.0 shows staff numbers itself (decision D-076).
/// </summary>
public static class FeatureCatalogue
{
    /// <summary>The id of the health badge, the only switchable feature built in P2.</summary>
    public const string Badge = "badge";

    // Read only, so a caller cannot change the shared list through a cast.
    private static readonly ReadOnlyCollection<CatalogueEntry> Entries = Array.AsReadOnly(new[]
    {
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
            "team-fixtures",
            "Team fixtures",
            "TeamFixtures",
            "The next match of the club's reserve and youth teams as small tiles next to the badge in the game's top bar."),
        new CatalogueEntry(
            Badge,
            "Health badge",
            "HealthBadge",
            "The T7UI badge on the main menu and in the game's top bar. Click it to see which features work."),
    });

    /// <summary>The six entries in the order above.</summary>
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
