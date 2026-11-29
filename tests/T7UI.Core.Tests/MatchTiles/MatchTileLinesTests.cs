// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core.MatchTiles;
using T7UI.Core.Settings;

using Xunit;

namespace T7UI.Core.Tests.MatchTiles;

public sealed class MatchTileLinesTests
{
    [Fact]
    [Trait("req", "REQ-CORE-03")]
    public void EveryLineStartsWithTheFeature()
    {
        string[] lines =
        {
            MatchTileLines.Installed("a; b"),
            MatchTileLines.IconPath("playerinfo.Condition", "visual function", true),
            MatchTileLines.ListSeen(MatchListKind.Squad, "match.Tactic.SquadOverviewPlayerInformation", "List`1", "SquadOverviewPlayerReference", 11),
            MatchTileLines.ValueSent("SignedWhole"),
            MatchTileLines.GameBind(),
            MatchTileLines.BoundAtFrameStep(3),
            MatchTileLines.LateBind(9),
            MatchTileLines.FirstTile(MatchTileKind.Expanded, MatchListKind.Squad),
            MatchTileLines.TileSize(120f, 110.5f, 100f, 40f),
            MatchTileLines.GameLook(MatchTileGameLook.OtherIcon),
            MatchTileLines.IconFollowed(),
            MatchTileLines.Left(MatchTileLeft.NoContent, 2),
            MatchTileLines.SwitchedOn(1, 11, 11, 11, 0),
            MatchTileLines.SwitchedOff(11, 0),
            MatchTileLines.ListLeft(11),
            MatchTileLines.RowsLetGo(4),
            MatchTileLines.ScreenOn(Screen.MatchScreen, 1, 11, 11, 11, 0),
            MatchTileLines.ScreenOff(Screen.MatchScreen, 11, 0),
        };

        foreach (string line in lines)
        {
            Assert.StartsWith("T7UI match-tiles ", line, StringComparison.Ordinal);
            Assert.DoesNotContain('\n', line);
        }
    }

    [Fact]
    [Trait("req", "REQ-MATCH-01")]
    public void TheValueLineIsTheDecisiveInGameFact()
    {
        Assert.Equal(
            "T7UI match-tiles debug: fact: the game sent a value to an inserted match tile text, first value SignedWhole",
            MatchTileLines.ValueSent("SignedWhole"));
    }

    [Theory]
    [Trait("req", "REQ-CORE-06")]
    [InlineData(true, "inserted texts bind the same path")]
    [InlineData(false, "tiles keep the game's look")]
    public void TheIconPathLineSaysWhetherThePathIsUsed(bool isCondition, string expected)
    {
        string line = MatchTileLines.IconPath("playerinfo.Condition", "visual function", isCondition);
        Assert.Contains("playerinfo.Condition", line, StringComparison.Ordinal);
        Assert.Contains(expected, line, StringComparison.Ordinal);
    }

    [Fact]
    [Trait("req", "REQ-CORE-08")]
    public void AMissingTextReadsUnknown()
    {
        Assert.Contains("binds unknown", MatchTileLines.IconPath(null, "direct", false), StringComparison.Ordinal);
    }

    [Fact]
    [Trait("req", "REQ-PERF-01")]
    public void NumbersAreWrittenTheSameInEveryCulture()
    {
        System.Globalization.CultureInfo before = System.Globalization.CultureInfo.CurrentCulture;
        try
        {
            System.Globalization.CultureInfo.CurrentCulture = new System.Globalization.CultureInfo("de-DE");
            Assert.Equal("T7UI match-tiles debug: fact: expanded tile 120 x 110.5 px, its line 100 x 40 px", MatchTileLines.TileSize(120f, 110.5f, 100f, 40f));
        }
        finally
        {
            System.Globalization.CultureInfo.CurrentCulture = before;
        }
    }

    [Theory]
    [Trait("req", "REQ-HEALTH-05")]
    [InlineData(MatchTileLeft.NoContent)]
    [InlineData(MatchTileLeft.UnknownShape)]
    [InlineData(MatchTileLeft.NoIcon)]
    [InlineData(MatchTileLeft.IconPathUnread)]
    [InlineData(MatchTileLeft.NotConditionPath)]
    [InlineData(MatchTileLeft.BookFull)]
    public void EveryReasonHasItsOwnWords(MatchTileLeft reason)
    {
        string words = MatchTileLines.Reason(reason);
        Assert.NotEqual("unknown reason", words);
        Assert.Contains(words, MatchTileLines.Left(reason, 1), StringComparison.Ordinal);
    }

    [Theory]
    [Trait("req", "REQ-MATCH-01")]
    [InlineData(MatchTileGameLook.OtherIcon)]
    [InlineData(MatchTileGameLook.IconHidden)]
    [InlineData(MatchTileGameLook.IconFaded)]
    [InlineData(MatchTileGameLook.NoIcon)]
    public void EveryGameLookReasonHasItsOwnWords(MatchTileGameLook reason)
    {
        string words = MatchTileLines.LookReason(reason);
        Assert.NotEqual("unknown reason", words);
        Assert.EndsWith(words, MatchTileLines.GameLook(reason), StringComparison.Ordinal);
    }

    [Fact]
    [Trait("req", "REQ-MATCH-01")]
    public void TheLateBindLineCarriesItsCount()
    {
        Assert.Equal(
            "T7UI match-tiles debug: fact: 9 inserted texts were still unbound at the periodic check while their tile's icon was bound; T7UI binds them at the next frame step",
            MatchTileLines.LateBind(9));
    }

    [Fact]
    [Trait("req", "REQ-MATCH-01")]
    public void TheGameLookReasonsAreAllDifferent()
    {
        MatchTileGameLook[] reasons = { MatchTileGameLook.OtherIcon, MatchTileGameLook.IconHidden, MatchTileGameLook.IconFaded, MatchTileGameLook.NoIcon };
        HashSet<string> words = new(StringComparer.Ordinal);
        foreach (MatchTileGameLook reason in reasons)
        {
            Assert.True(words.Add(MatchTileLines.LookReason(reason)));
        }
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-05")]
    public void TheLeftLineCarriesTheCountTheInGameCheckReads()
    {
        Assert.Equal(
            "T7UI match-tiles debug: fact: 7 tiles kept the game's look: the condition switch is in neither the expanded nor the collapsed tile shape",
            MatchTileLines.Left(MatchTileLeft.UnknownShape, 7));
    }

    [Fact]
    [Trait("req", "REQ-CORE-08")]
    public void TheRowsLetGoLineCarriesItsCount()
    {
        Assert.Equal(
            "T7UI match-tiles debug: fact: 12 texts in rows the list no longer shows were taken out",
            MatchTileLines.RowsLetGo(12));
    }

    [Fact]
    [Trait("req", "REQ-REL-06")]
    public void ACountOfOneTakesTheSingular()
    {
        Assert.Equal(
            "T7UI match-tiles debug: fact: Squad list a.b, data List`1 of 1 item, first item Ref",
            MatchTileLines.ListSeen(MatchListKind.Squad, "a.b", "List`1", "Ref", 1));
        Assert.Equal(
            "T7UI match-tiles debug: fact: 1 inserted text sat in a tile already bound; T7UI bound it at the frame step",
            MatchTileLines.BoundAtFrameStep(1));
        Assert.Equal(
            "T7UI match-tiles debug: fact: 1 inserted text was still unbound at the periodic check while its tile's icon was bound; T7UI binds it at the next frame step",
            MatchTileLines.LateBind(1));
        Assert.Equal(
            "T7UI match-tiles debug: fact: 1 tile kept the game's look: the condition switch holds no condition icon",
            MatchTileLines.Left(MatchTileLeft.NoIcon, 1));
        Assert.Equal(
            "T7UI match-tiles debug: fact: 1 text in a row the list no longer shows was taken out",
            MatchTileLines.RowsLetGo(1));
        Assert.Equal(
            "T7UI match-tiles switched on live: 1 squad bar list, 1 tile seen, 1 text added, 1 bound at once; 1 failed",
            MatchTileLines.SwitchedOn(1, 1, 1, 1, 1));
        Assert.Equal(
            "T7UI match-tiles switched off: 1 text removed, the game's tiles restored; 1 step failed",
            MatchTileLines.SwitchedOff(1, 1));
        Assert.Equal(
            "T7UI match-tiles a squad bar list left the screen: 1 text taken out",
            MatchTileLines.ListLeft(1));
    }

    [Fact]
    [Trait("req", "REQ-REL-06")]
    public void OtherCountsTakeThePlural()
    {
        Assert.Equal(
            "T7UI match-tiles debug: fact: Squad list a.b, data List`1 of 0 items, first item Ref",
            MatchTileLines.ListSeen(MatchListKind.Squad, "a.b", "List`1", "Ref", 0));
        Assert.Equal(
            "T7UI match-tiles debug: fact: 4 inserted texts sat in tiles already bound; T7UI bound them at the frame step",
            MatchTileLines.BoundAtFrameStep(4));
        Assert.Equal(
            "T7UI match-tiles a squad bar list left the screen: 11 texts taken out",
            MatchTileLines.ListLeft(11));
        Assert.Equal(
            "T7UI match-tiles switched on live: 2 squad bar lists, 0 tiles seen, 0 texts added, 0 bound at once",
            MatchTileLines.SwitchedOn(2, 0, 0, 0, 0));
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-05")]
    public void FailuresAreOnlyMentionedWhenThereAreSome()
    {
        Assert.DoesNotContain("failed", MatchTileLines.SwitchedOn(1, 2, 2, 2, 0), StringComparison.Ordinal);
        Assert.EndsWith("; 3 failed", MatchTileLines.SwitchedOn(1, 2, 2, 2, 3), StringComparison.Ordinal);
        Assert.DoesNotContain("failed", MatchTileLines.SwitchedOff(2, 0), StringComparison.Ordinal);
        Assert.EndsWith("; 1 step failed", MatchTileLines.SwitchedOff(2, 1), StringComparison.Ordinal);
    }

    [Fact]
    [Trait("req", "REQ-SET-05")]
    public void ResearchFactsAreDebugLines()
    {
        string[] facts =
        {
            MatchTileLines.IconPath("playerinfo.Condition", "visual function", true),
            MatchTileLines.ListSeen(MatchListKind.Subs, "sublist", "List`1", null, 7),
            MatchTileLines.ValueSent("SignedWhole"),
            MatchTileLines.GameBind(),
            MatchTileLines.BoundAtFrameStep(3),
            MatchTileLines.LateBind(9),
            MatchTileLines.TileSize(1f, 2f, 3f, 4f),
            MatchTileLines.GameLook(MatchTileGameLook.NoIcon),
            MatchTileLines.IconFollowed(),
            MatchTileLines.Left(MatchTileLeft.BookFull, 1),
            MatchTileLines.RowsLetGo(2),
        };

        foreach (string line in facts)
        {
            Assert.StartsWith("T7UI match-tiles debug: fact: ", line, StringComparison.Ordinal);
        }

        Assert.Equal("T7UI match-tiles debug: fact: the game's own bind reached an inserted match tile text", MatchTileLines.GameBind());
    }

    [Fact]
    [Trait("req", "REQ-SET-05")]
    public void TheEverydayLinesAreNotDebugLines()
    {
        string[] lines =
        {
            MatchTileLines.Installed("a"),
            MatchTileLines.FirstTile(MatchTileKind.Collapsed, MatchListKind.Subs),
            MatchTileLines.SwitchedOn(1, 2, 2, 2, 0),
            MatchTileLines.SwitchedOff(2, 0),
            MatchTileLines.ListLeft(2),
            MatchTileLines.ScreenOn(Screen.MatchScreen, 1, 2, 2, 2, 0),
            MatchTileLines.ScreenOff(Screen.MatchScreen, 2, 0),
        };

        foreach (string line in lines)
        {
            Assert.DoesNotContain(" debug: ", line, StringComparison.Ordinal);
        }
    }

    [Fact]
    [Trait("req", "REQ-SET-04")]
    public void TheScreenLinesNameTheScreen()
    {
        Assert.Equal(
            "T7UI match-tiles screen MatchScreen switched on live: 1 squad bar list, 11 tiles seen, 11 texts added, 11 bound at once",
            MatchTileLines.ScreenOn(Screen.MatchScreen, 1, 11, 11, 11, 0));
        Assert.Equal(
            "T7UI match-tiles screen MatchScreen switched off live: 11 texts removed, the game's tiles restored",
            MatchTileLines.ScreenOff(Screen.MatchScreen, 11, 0));
        Assert.EndsWith("; 2 failed", MatchTileLines.ScreenOn(Screen.MatchScreen, 1, 2, 2, 2, 2), StringComparison.Ordinal);
        Assert.EndsWith("; 3 steps failed", MatchTileLines.ScreenOff(Screen.MatchScreen, 2, 3), StringComparison.Ordinal);
    }

    [Fact]
    [Trait("req", "REQ-SET-02")]
    public void TheFeatureSwitchLinesKeepTheirWording()
    {
        Assert.Equal(
            "T7UI match-tiles switched on live: 1 squad bar list, 11 tiles seen, 11 texts added, 11 bound at once",
            MatchTileLines.SwitchedOn(1, 11, 11, 11, 0));
        Assert.Equal(
            "T7UI match-tiles switched off: 11 texts removed, the game's tiles restored",
            MatchTileLines.SwitchedOff(11, 0));
    }

    [Theory]
    [Trait("req", "REQ-MATCH-01")]
    [InlineData(MatchTileKind.Expanded, "first expanded tile changed")]
    [InlineData(MatchTileKind.Collapsed, "first collapsed tile changed")]
    public void TheFirstTileLineNamesItsKind(MatchTileKind kind, string expected)
    {
        Assert.Contains(expected, MatchTileLines.FirstTile(kind, MatchListKind.Squad), StringComparison.Ordinal);
    }
}
