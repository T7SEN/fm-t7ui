// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core.MatchTiles;

using Xunit;

namespace T7UI.Core.Tests.MatchTiles;

public sealed class MatchTileRulesTests
{
    [Theory]
    [Trait("req", "REQ-MATCH-01")]
    [InlineData("match.Tactic.SquadOverviewPlayerInformation", "PlayersList")]
    [InlineData("match.Tactic.SquadOverviewPlayerInformation", "PlayersListSmall")]
    [InlineData("match.tactic.SquadOverviewPlayerInformation", null)]
    [InlineData("SquadOverviewPlayerInformation", "")]
    public void ThePlayerListsAreRecognisedByTheLastPartOfTheirBindingWhateverTheirName(string path, string? name)
    {
        Assert.Equal(MatchListKind.Squad, MatchTileRules.ListKindOf(path, name));
    }

    // The template outline binds every substitutes' list to the remapped key "sublist" itself.
    [Theory]
    [Trait("req", "REQ-MATCH-01")]
    [InlineData("SubsPlayersList")]
    [InlineData("SubsPlayersListSmall")]
    [InlineData("subscollapsedlist")]
    [InlineData("subscollapsedlistsmall")]
    public void TheSubstitutesListsAreRecognisedByTheirKeyAndTheirName(string name)
    {
        Assert.Equal(MatchListKind.Subs, MatchTileRules.ListKindOf("sublist", name));
    }

    [Theory]
    [Trait("req", "REQ-CORE-05")]
    [InlineData("sublist", null)]
    [InlineData("sublist", "")]
    [InlineData("sublist", "PlayersList")]
    [InlineData("sublist", "subsplayerslist")]
    [InlineData("sublist", "SubsCollapsedList")]
    [InlineData("sublist", "SubsPlayersListExtra")]
    [InlineData("Sublist", "SubsPlayersList")]
    [InlineData("match.sublist", "SubsPlayersList")]
    [InlineData("sublist.", "SubsPlayersList")]
    [InlineData("match.tactic.SquadOverviewPlayerInformationSubsOnly", "SubsPlayersList")]
    [InlineData("match.tactic.SquadOverviewPlayerInformationSubsOnly", null)]
    public void ASubstitutesListNeedsBothTheExactKeyAndAnExactName(string path, string? name)
    {
        Assert.Equal(MatchListKind.None, MatchTileRules.ListKindOf(path, name));
    }

    [Theory]
    [Trait("req", "REQ-CORE-05")]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("match.MatchLatestScores")]
    [InlineData("match.Tactic.SquadOverviewPlayerInformation.")]
    [InlineData("match.Tactic.squadoverviewplayerinformation")]
    [InlineData("match.Tactic.SquadOverviewPlayerInformationExtra")]
    [InlineData("shortcutdata.Shortcuts")]
    public void AnyOtherListIsNone(string? path)
    {
        Assert.Equal(MatchListKind.None, MatchTileRules.ListKindOf(path, "SubsPlayersList"));
        Assert.Equal(MatchListKind.None, MatchTileRules.ListKindOf(path, null));
    }

    [Theory]
    [Trait("req", "REQ-MATCH-01")]
    [InlineData(true, true, MatchTileKind.Expanded)]
    [InlineData(false, false, MatchTileKind.Collapsed)]
    [InlineData(true, false, MatchTileKind.None)]
    [InlineData(false, true, MatchTileKind.None)]
    public void TheTileShapeComesFromTheSwitchSurroundings(bool parentIsClassOnChange, bool ratingIsSibling, MatchTileKind expected)
    {
        Assert.Equal(expected, MatchTileRules.KindOf(parentIsClassOnChange, ratingIsSibling));
    }

    [Theory]
    [Trait("req", "REQ-CORE-06")]
    [InlineData("playerinfo.Condition", true)]
    [InlineData("player.Condition", true)]
    [InlineData("Condition", true)]
    [InlineData("playerinfo.MatchInjuryType", false)]
    [InlineData("playerinfo.ConditionString", false)]
    [InlineData("playerinfo.condition", false)]
    [InlineData("playerinfo.Condition.", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void OnlyAConditionPathReadFromTheIconIsUsed(string? path, bool expected)
    {
        Assert.Equal(expected, MatchTileRules.IsConditionPath(path));
    }

    [Theory]
    [Trait("req", "REQ-MATCH-01")]
    [InlineData(100, 100, false)]
    [InlineData(100, 700, false)]
    [InlineData(100, 701, true)]
    [InlineData(0, 601, true)]
    public void APendingTileWaitsAboutTenSeconds(int born, int now, bool expired)
    {
        Assert.Equal(expired, MatchTileRules.IsPendingExpired(born, now));
    }

    [Theory]
    [Trait("req", "REQ-PERF-01")]
    [InlineData(0, 15, true)]
    [InlineData(15, 15, true)]
    [InlineData(16, 15, false)]
    [InlineData(59, 60, false)]
    [InlineData(120, 60, true)]
    public void PeriodicStepsRunOnTheirFrames(int frame, int period, bool due)
    {
        Assert.Equal(due, MatchTileRules.IsDue(frame, period));
    }

    [Fact]
    [Trait("req", "REQ-PERF-01")]
    public void APeriodBelowOneIsRefused()
    {
        _ = Assert.Throws<ArgumentOutOfRangeException>(() => MatchTileRules.IsDue(10, 0));
    }

    [Fact]
    [Trait("req", "REQ-PERF-01")]
    public void TheBoundsAreSmallAndPositive()
    {
        Assert.InRange(MatchTileRules.ListLimit, 3, 16);
        Assert.InRange(MatchTileRules.TextsPerList, 20, 128);
        Assert.InRange(MatchTileRules.RecheckFrames, 1, 60);
        Assert.InRange(MatchTileRules.ValidityFrames, 1, 600);
        Assert.Equal(600, MatchTileRules.PendingFrames);
        Assert.True(MatchTileRules.MaxTileDepth >= 8);
        Assert.True(MatchTileRules.MaxListDepth >= 8);
    }

    [Fact]
    [Trait("req", "REQ-MATCH-01")]
    public void ATileLooksAgainSoonAfterAValueBeforeThePeriodicCheck()
    {
        Assert.InRange(MatchTileRules.SoonChecks, 1, 2);
        Assert.True(MatchTileRules.SoonChecks < MatchTileRules.RecheckFrames);
        Assert.InRange(MatchTileRules.SoonLimit, MatchTileRules.TextsPerList, MatchTileRules.ListLimit * MatchTileRules.TextsPerList);
    }

    [Fact]
    [Trait("req", "REQ-PERF-01")]
    public void TheRowCheckIsBoundedButCanKeepUpWithAList()
    {
        Assert.InRange(MatchTileRules.PrunePerStep, 1, MatchTileRules.TextsPerList);
        Assert.True(MatchTileRules.PrunePerStep >= 16, "A whole bar of rows let go is taken out within two checks.");
    }
}
