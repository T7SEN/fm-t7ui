// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core.MergedTechnicals;
using T7UI.Core.Settings;

using Xunit;

namespace T7UI.Core.Tests.MergedTechnicals;

public sealed class MergedLinesTests
{
    [Fact]
    [Trait("req", "REQ-CORE-05")]
    public void TheInstalledLineNamesThePatchedMethods()
    {
        Assert.Equal(
            "T7UI merged-technicals installed: postfixes on SI.Bindable.StreamedObjectList.SetList, StreamedListView.OnAttachToPanel and "
            + "StreamedListView.OnDetachFromPanel; Technical and Set Pieces lists in one column become one list",
            MergedLines.Installed());
    }

    [Fact]
    [Trait("req", "REQ-PLAYER-03")]
    public void TheCultureLineNamesEveryFact()
    {
        CultureChoice choice = CultureChoice.Pick("de-DE", null);

        string line = MergedLines.Culture(choice, "de-DE", "en-GB", "en-US", "not set", "not set", icu: true);

        Assert.Equal(
            "T7UI merged-technicals debug: fact: names ordered in culture de-DE (from the game's language); game language \"de-DE\", "
            + "game default culture \"en-GB\", Windows culture \"en-US\"; invariant mode not set, UseNls not set, ICU yes",
            line);
    }

    [Fact]
    [Trait("req", "REQ-PLAYER-03")]
    public void TheNotMappedLineSaysTheFallback()
    {
        Assert.Equal(
            "T7UI merged-technicals debug: fact: the game's language \"English\" and default culture \"\" name no culture; "
            + "names are ordered by the invariant culture's linguistic comparison",
            MergedLines.NotMapped("English", null));
    }

    [Fact]
    [Trait("req", "REQ-PLAYER-01")]
    public void TheFirstMergeLineNamesTypesAndCounts()
    {
        string line = MergedLines.FirstMerge("List`1", 10, "List`1", 4, "FM.UI.PlayerAttributeReference", "Il2CppSystem.Collections.ArrayList", 14, sourceIsMerged: true);

        Assert.Equal(
            "T7UI merged-technicals debug: fact: first pair: Technical List`1 of 10, Set Pieces List`1 of 4, items FM.UI.PlayerAttributeReference; "
            + "merged list Il2CppSystem.Collections.ArrayList of 14; list ItemCount after the merge 14; SourceData is the merged list: yes",
            line);
        Assert.EndsWith("SourceData is the merged list: no", MergedLines.FirstMerge(null, 1, null, 1, null, null, 2, sourceIsMerged: false), StringComparison.Ordinal);
    }

    [Fact]
    [Trait("req", "REQ-PLAYER-01")]
    public void TheMergedLineNamesCountsPlaceAndOrderSource()
    {
        Assert.Equal(
            "T7UI merged-technicals merged 10 + 4 rows and ordered (Person/Technical, order worked out from the shown names)",
            MergedLines.Merged("Person/Technical", 10, 4, remembered: false));
        Assert.EndsWith("(player/Technicalk, order remembered)", MergedLines.Merged("player/Technicalk", 10, 4, remembered: true));
    }

    [Fact]
    [Trait("req", "REQ-PLAYER-02")]
    public void LeftAsTheGameShowsLinesGiveTheReason()
    {
        Assert.Equal(
            "T7UI merged-technicals left as the game shows (SelectedPerson/-): no partner list sits beside it in one column",
            MergedLines.NotPaired("SelectedPerson/-", PairSearch.NoPartner));
        Assert.EndsWith("more than one partner list sits beside it", MergedLines.NotPaired("x", PairSearch.Ambiguous));
        Assert.Equal(
            "T7UI merged-technicals left as the game shows (Person/Technical): " + MergePlan.RowsReason,
            MergedLines.GivenUp("Person/Technical", MergePlan.RowsReason));
    }

    [Fact]
    [Trait("req", "REQ-PLAYER-01")]
    public void TheFirstBindLineSaysWhetherSourceDataIsThePassedList()
    {
        Assert.Equal(
            "T7UI merged-technicals debug: fact: the game gave Person.AttributesTechnical a List`1 of 10 items through SetList; SourceData is that same list: yes",
            MergedLines.FirstBind("Person.AttributesTechnical", "List`1", 10, sourceIsPassed: true));
    }

    [Fact]
    [Trait("req", "REQ-SET-02")]
    public void SwitchLinesCountAndNameFailures()
    {
        Assert.Equal("T7UI merged-technicals open screens walked: 2 Technical lists queued to merge", MergedLines.OpenScreens(2, 0));
        Assert.Equal("T7UI merged-technicals switched off live: 3 pairs back to the game's two lists; 1 failed", MergedLines.SwitchedOff(3, 1));
        Assert.Equal("T7UI merged-technicals removed: 0 pairs back to the game's two lists", MergedLines.Removed(0, 0));
    }

    [Fact]
    [Trait("req", "REQ-CORE-08")]
    public void LimitAndFactLinesAreOneLine()
    {
        Assert.Equal("T7UI merged-technicals pair limit reached: 16 pairs on screen; further pairs are left as the game shows them", MergedLines.PairsFull(16));
        Assert.Contains("5 attribute lists", MergedLines.NotFound(5), StringComparison.Ordinal);
        Assert.Equal("T7UI merged-technicals order corrected once (a b)", MergedLines.Corrected("a\nb"));
        Assert.Contains("without SetList (p)", MergedLines.Changed("p"), StringComparison.Ordinal);
        Assert.Equal("T7UI merged-technicals language changed: names now ordered in culture fr-FR (was en-GB)", MergedLines.LanguageChanged("en-GB", "fr-FR"));
        Assert.Equal("T7UI merged-technicals merging again after a quiet spell (Person/Technical, try 1 of 3)", MergedLines.Retried("Person/Technical", 1, MergeLoopGuard.MaxRetries));
    }

    [Fact]
    [Trait("req", "REQ-SET-05")]
    public void ResearchFactsAreDebugLines()
    {
        string[] facts =
        {
            MergedLines.Culture(CultureChoice.Pick("de-DE", null), "de-DE", null, null, "x", "y", icu: false),
            MergedLines.NotMapped("English", null),
            MergedLines.FirstBind("p", "List`1", 1, sourceIsPassed: false),
            MergedLines.FirstMerge(null, 1, null, 1, null, null, 2, sourceIsMerged: false),
            MergedLines.Changed("p"),
            MergedLines.NotFound(5),
        };

        foreach (string line in facts)
        {
            Assert.StartsWith("T7UI merged-technicals debug: fact: ", line, StringComparison.Ordinal);
            Assert.DoesNotContain('\n', line);
        }

        Assert.Equal(
            "T7UI merged-technicals debug: fact: 5 attribute lists were not on screen with a partner within ten seconds; they are left as the game shows them",
            MergedLines.NotFound(5));
    }

    [Fact]
    [Trait("req", "REQ-SET-05")]
    public void TheEverydayLinesAreNotDebugLines()
    {
        string[] lines =
        {
            MergedLines.Installed(),
            MergedLines.Merged("p", 10, 4, remembered: false),
            MergedLines.SwitchedOff(1, 0),
            MergedLines.OpenScreens(1, 0),
            MergedLines.ScreenOff(Screen.PlayerTooltip, 1, 0),
            MergedLines.ScreenOn(Screen.PlayerTooltip, 1, 0),
        };

        foreach (string line in lines)
        {
            Assert.DoesNotContain(" debug: ", line, StringComparison.Ordinal);
        }
    }

    [Fact]
    [Trait("req", "REQ-SET-04")]
    public void TheScreenOffLineNamesTheScreenAndCountsPairs()
    {
        Assert.Equal(
            "T7UI merged-technicals screen PlayerTooltip switched off live: 2 pairs back to the game's two lists",
            MergedLines.ScreenOff(Screen.PlayerTooltip, 2, 0));
        Assert.Equal(
            "T7UI merged-technicals screen PlayerProfile switched off live: 1 pair back to the game's two lists; 1 failed",
            MergedLines.ScreenOff(Screen.PlayerProfile, 1, 1));
    }

    [Fact]
    [Trait("req", "REQ-SET-04")]
    public void TheScreenOnLineNamesTheScreenAndTheWalk()
    {
        Assert.Equal(
            "T7UI merged-technicals screen PlayerProfile switched on live: open screens walked, 1 Technical list queued to merge",
            MergedLines.ScreenOn(Screen.PlayerProfile, 1, 0));
        Assert.EndsWith("; 2 failed", MergedLines.ScreenOn(Screen.PlayerTooltip, 0, 2), StringComparison.Ordinal);
    }

    [Fact]
    [Trait("req", "REQ-REL-06")]
    public void ACountOfOneTakesTheSingular()
    {
        Assert.Equal(
            "T7UI merged-technicals debug: fact: the game gave a.b a List`1 of 1 item through SetList; SourceData is that same list: yes",
            MergedLines.FirstBind("a.b", "List`1", 1, true));
        Assert.Equal("T7UI merged-technicals open screens walked: 1 Technical list queued to merge", MergedLines.OpenScreens(1, 0));
        Assert.Equal("T7UI merged-technicals switched off live: 1 pair back to the game's two lists", MergedLines.SwitchedOff(1, 0));
        Assert.Equal("T7UI merged-technicals removed: 1 pair back to the game's two lists; 1 failed", MergedLines.Removed(1, 1));
        Assert.Equal(
            "T7UI merged-technicals debug: fact: 1 attribute list was not on screen with a partner within ten seconds; it is left as the game shows it",
            MergedLines.NotFound(1));
    }

    [Fact]
    [Trait("req", "REQ-REL-06")]
    public void OtherCountsTakeThePlural()
    {
        Assert.Equal("T7UI merged-technicals open screens walked: 0 Technical lists queued to merge", MergedLines.OpenScreens(0, 0));
        Assert.Equal(
            "T7UI merged-technicals debug: fact: 3 attribute lists were not on screen with a partner within ten seconds; they are left as the game shows them",
            MergedLines.NotFound(3));
    }

    [Fact]
    [Trait("req", "REQ-CORE-05")]
    public void EveryLineStartsWithTheFeatureId()
    {
        Assert.StartsWith("T7UI merged-technicals ", MergedLines.Installed(), StringComparison.Ordinal);
        Assert.Equal("merged-technicals", MergedLines.FeatureId);
        _ = Assert.Throws<ArgumentNullException>(() => MergedLines.Culture(null!, null, null, null, "x", "y", false));
    }
}
