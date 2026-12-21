// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core.Health;

using Xunit;

namespace T7UI.Core.Tests.Health;

public sealed class FeatureCatalogueTests
{
    [Fact]
    [Trait("req", "REQ-SET-03")]
    public void SixSwitchesInTableOrder()
    {
        IReadOnlyList<CatalogueEntry> entries = FeatureCatalogue.Switchable;

        Assert.Equal(6, entries.Count);
        Assert.Equal(new CatalogueEntry("squad-condition", "Squad condition", "SquadCondition", "Condition and Match Sharpness as coloured %, the game's injury icon for injured players, the game's Morale word without its icon, and full column headers in the Squad and Tactics tables."), entries[0]);
        Assert.Equal(new CatalogueEntry("jadedness", "Jadedness", "Jadedness", "Jadedness as a number in the game's own Fatigue column of the Squad and Tactics tables (in the game's Reports, Injuries and Risk Assessment views, or added through the game's column menu)."), entries[1]);
        Assert.Equal(new CatalogueEntry("merged-technicals", "Merged technicals", "MergedTechnicals", "Technical and Set Pieces as one alphabetical list for outfield players where the game shows both in one column, such as the player profile and the player hover tooltip (Tactics included)."), entries[2]);
        Assert.Equal(new CatalogueEntry("match-tiles", "Match tiles", "MatchTiles", "The squad bar of the live match screen: coloured Condition % in place of the condition icon, in the expanded and the collapsed bar."), entries[3]);
        Assert.Equal(new CatalogueEntry("team-fixtures", "Team fixtures", "TeamFixtures", "The next match of the club's reserve and youth teams in a small box next to the badge in the game's top bar."), entries[4]);
        Assert.Equal(new CatalogueEntry("badge", "Health badge", "HealthBadge", "The T7UI badge on the main menu and in the game's top bar. Click it to see which features work."), entries[5]);
    }

    [Fact]
    [Trait("req", "REQ-SET-03")]
    public void ListIsMadeOnce()
    {
        Assert.Same(FeatureCatalogue.Switchable, FeatureCatalogue.Switchable);
    }

    [Fact]
    [Trait("req", "REQ-SET-03")]
    public void ListCannotBeChangedThroughACast()
    {
        IReadOnlyList<CatalogueEntry> entries = FeatureCatalogue.Switchable;

        Assert.False(entries is CatalogueEntry[]);
    }

    [Fact]
    [Trait("req", "REQ-FIX-05")]
    public void TeamFixturesIdFindsItsSwitch()
    {
        CatalogueEntry? entry = FeatureCatalogue.Find("team-fixtures");

        Assert.NotNull(entry);
        Assert.Equal("TeamFixtures", entry.SwitchKey);
    }

    [Fact]
    [Trait("req", "REQ-SET-03")]
    public void BadgeIdFindsTheHealthBadgeSwitch()
    {
        CatalogueEntry? entry = FeatureCatalogue.Find(FeatureCatalogue.Badge);

        Assert.NotNull(entry);
        Assert.Equal("HealthBadge", entry.SwitchKey);
    }

    [Fact]
    [Trait("req", "REQ-SET-03")]
    public void FindReturnsTheEntryForEachId()
    {
        foreach (CatalogueEntry entry in FeatureCatalogue.Switchable)
        {
            Assert.Same(entry, FeatureCatalogue.Find(entry.Id));
        }
    }

    [Theory]
    [Trait("req", "REQ-SET-03")]
    [InlineData("")]
    [InlineData("colours")]
    [InlineData("Badge")]
    [InlineData("StaffNumbers")]
    [InlineData("staff-numbers")]
    [InlineData("staff-search")]
    public void FindReturnsNullForAnyOtherId(string id)
    {
        Assert.Null(FeatureCatalogue.Find(id));
    }

    [Fact]
    [Trait("req", "REQ-SET-03")]
    public void IdsAndKeysAreUnique()
    {
        HashSet<string> ids = new(StringComparer.Ordinal);
        HashSet<string> keys = new(StringComparer.OrdinalIgnoreCase);

        foreach (CatalogueEntry entry in FeatureCatalogue.Switchable)
        {
            Assert.True(ids.Add(entry.Id), entry.Id);
            Assert.True(keys.Add(entry.SwitchKey), entry.SwitchKey);
        }
    }

    [Fact]
    [Trait("req", "REQ-SET-03")]
    public void DescriptionsUseNoDashesAsPunctuation()
    {
        foreach (CatalogueEntry entry in FeatureCatalogue.Switchable)
        {
            Assert.DoesNotContain('\u2013', entry.Description);
            Assert.DoesNotContain('\u2014', entry.Description);
        }
    }
}
