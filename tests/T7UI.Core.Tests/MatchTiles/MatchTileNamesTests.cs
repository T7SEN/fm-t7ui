// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core.MatchTiles;

using Xunit;

namespace T7UI.Core.Tests.MatchTiles;

public sealed class MatchTileNamesTests
{
    [Fact]
    [Trait("req", "REQ-COL-04")]
    public void BothTilesUseTheRatingTextsFontClass()
    {
        Assert.Contains("body-sm-strong", MatchTileNames.ClassesFor(MatchTileKind.Expanded));
        Assert.Contains("body-sm-strong", MatchTileNames.ClassesFor(MatchTileKind.Collapsed));
        Assert.Contains("content-no-wrap", MatchTileNames.ClassesFor(MatchTileKind.Expanded));
        Assert.Contains("content-no-wrap", MatchTileNames.ClassesFor(MatchTileKind.Collapsed));
    }

    [Fact]
    [Trait("req", "REQ-MATCH-01")]
    public void OnlyTheExpandedTileFadesWithTheLine()
    {
        Assert.Contains("body-language-morph-rest", MatchTileNames.ClassesFor(MatchTileKind.Expanded));
        Assert.DoesNotContain("body-language-morph-rest", MatchTileNames.ClassesFor(MatchTileKind.Collapsed));
    }

    [Theory]
    [Trait("req", "REQ-COL-04")]
    [InlineData(MatchTileKind.Expanded)]
    [InlineData(MatchTileKind.Collapsed)]
    public void TheNumberTakesTheIconsPlaceWithNoMarginOfItsOwn(MatchTileKind kind)
    {
        foreach (string styleClass in MatchTileNames.ClassesFor(kind))
        {
            Assert.DoesNotContain("margin", styleClass, StringComparison.Ordinal);
        }
    }

    [Fact]
    [Trait("req", "REQ-CORE-05")]
    public void AnUnknownTileHasNoClasses()
    {
        Assert.Empty(MatchTileNames.ClassesFor(MatchTileKind.None));
    }

    [Fact]
    [Trait("req", "REQ-MATCH-01")]
    public void TheSubstitutesListsAreTheFourFromTheSquadOverviewTemplate()
    {
        string[] fromTheTemplate = { "SubsPlayersList", "SubsPlayersListSmall", "subscollapsedlist", "subscollapsedlistsmall" };
        Assert.Equal(fromTheTemplate, MatchTileNames.SubsListNames);
        Assert.Equal("sublist", MatchTileNames.SubsListBinding);
        Assert.DoesNotContain('.', MatchTileNames.SubsListBinding);
    }

    [Fact]
    [Trait("req", "REQ-CORE-06")]
    public void TheTextsNameIsNotAGameName()
    {
        string[] gameNames =
        {
            MatchTileNames.RowRoot, MatchTileNames.ConditionSwitch, MatchTileNames.ConditionIcon,
            MatchTileNames.RatingBackground, MatchTileNames.Face, MatchTileNames.FaceLabel,
        };
        Assert.DoesNotContain(MatchTileNames.TextName, gameNames);
        Assert.StartsWith("T7UI", MatchTileNames.TextName, StringComparison.Ordinal);
    }
}
