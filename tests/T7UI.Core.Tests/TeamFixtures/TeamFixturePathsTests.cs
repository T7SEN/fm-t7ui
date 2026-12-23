// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core.TeamFixtures;

using Xunit;

namespace T7UI.Core.Tests.TeamFixtures;

public sealed class TeamFixturePathsTests
{
    [Fact]
    [Trait("req", "REQ-FIX-01")]
    public void SlotsComeInBarOrder()
    {
        Assert.Equal(new[] { TeamSlot.Reserves, TeamSlot.TopYouth, TeamSlot.NextYouth }, TeamFixturePaths.Slots);
    }

    [Theory]
    [Trait("req", "REQ-FIX-02")]
    [InlineData(TeamSlot.Reserves, TilePart.Label, "human.Club.ReservesTeam.TeamTypeStringTypeOnlyAbbreviated")]
    [InlineData(TeamSlot.TopYouth, TilePart.Label, "human.Club.HighestLevelYouthTeam.TeamTypeStringTypeOnlyAbbreviated")]
    [InlineData(TeamSlot.TopYouth, TilePart.Opponent, "human.Club.HighestLevelYouthTeam.NextFixture.TeamOpponent.AbbreviatedName")]
    [InlineData(TeamSlot.NextYouth, TilePart.Venue, "human.Club.SecondHighestLevelYouthTeam.NextMatchLocationString")]
    [InlineData(TeamSlot.TopYouth, TilePart.Days, "human.Club.HighestLevelYouthTeam.NextMatchDaysText")]
    [InlineData(TeamSlot.NextYouth, TilePart.Date, "human.Club.SecondHighestLevelYouthTeam.NextFixture.FixtureDate")]
    [InlineData(TeamSlot.Reserves, TilePart.Team, "human.Club.ReservesTeam.Name")]
    [InlineData(TeamSlot.TopYouth, TilePart.Location, "human.Club.HighestLevelYouthTeam.NextMatchLocation")]
    [InlineData(TeamSlot.TopYouth, TilePart.HomeTeam, "human.Club.HighestLevelYouthTeam.NextFixture.HomeTeam.Name")]
    [InlineData(TeamSlot.TopYouth, TilePart.OpponentLocation, "human.Club.HighestLevelYouthTeam.NextFixture.TeamOpponent.NextMatchLocation")]
    [InlineData(TeamSlot.NextYouth, TilePart.MatchSign, "human.Club.SecondHighestLevelYouthTeam.NextFixture.MatchVenueShort")]
    public void EachSlotAndPartHasItsPath(TeamSlot slot, TilePart part, string path)
    {
        Assert.Equal(path, TeamFixturePaths.For(slot, part));
    }

    [Fact]
    [Trait("req", "REQ-FIX-02")]
    public void TheDateUsesTheGamesTextFormatFunctionWithTheWeekdayFormat()
    {
        Assert.Equal("aeb3536b8c3b6e64b8690d740a14587c", TeamFixturePaths.DateFunctionGuid);
        Assert.Equal("[%date#1-short_day_month]", TeamFixturePaths.DateFormat);
    }

    [Fact]
    [Trait("req", "REQ-FIX-02")]
    public void TheDateItemIndexIsTheOneTheFormatNames()
    {
        Assert.Equal("1", TeamFixturePaths.DateIndex);
        Assert.Contains("#" + TeamFixturePaths.DateIndex + "-", TeamFixturePaths.DateFormat, StringComparison.Ordinal);
    }

    [Fact]
    [Trait("req", "REQ-FIX-03")]
    public void TheNoMatchTextIsTheGamesOwn()
    {
        // "No upcoming fixtures" in the game's language, read on 27.2.1.
        Assert.Equal("eae2be944eee9e2449baef416111a087", TeamFixturePaths.NoMatchFunctionGuid);
        Assert.Equal(18709, TeamFixturePaths.NoMatchTextId);
    }

    [Fact]
    [Trait("req", "REQ-FIX-02")]
    public void EverySlotAndPartHasItsOwnPath()
    {
        HashSet<string> paths = new(StringComparer.Ordinal);
        foreach (TeamSlot slot in TeamFixturePaths.Slots)
        {
            foreach (TilePart part in Enum.GetValues<TilePart>())
            {
                Assert.True(paths.Add(TeamFixturePaths.For(slot, part)), slot + " " + part);
            }
        }

        Assert.Equal(30, paths.Count);
    }

    [Fact]
    [Trait("req", "REQ-FIX-02")]
    public void APathIsBuiltOnceAndKept()
    {
        Assert.Same(TeamFixturePaths.For(TeamSlot.Reserves, TilePart.Date), TeamFixturePaths.For(TeamSlot.Reserves, TilePart.Date));
    }

    [Theory]
    [Trait("req", "REQ-FIX-01")]
    [InlineData(TeamSlot.Reserves, "reserves")]
    [InlineData(TeamSlot.TopYouth, "top-youth")]
    [InlineData(TeamSlot.NextYouth, "next-youth")]
    public void EachSlotHasAShortName(TeamSlot slot, string name)
    {
        Assert.Equal(name, TeamFixturePaths.Name(slot));
    }

    [Fact]
    [Trait("req", "REQ-FIX-02")]
    public void AnUnknownSlotOrPartThrows()
    {
        _ = Assert.Throws<ArgumentOutOfRangeException>(() => TeamFixturePaths.For((TeamSlot)7, TilePart.Label));
        _ = Assert.Throws<ArgumentOutOfRangeException>(() => TeamFixturePaths.For(TeamSlot.Reserves, (TilePart)10));
        _ = Assert.Throws<ArgumentOutOfRangeException>(() => TeamFixturePaths.Name((TeamSlot)7));
    }

    [Fact]
    [Trait("req", "REQ-FIX-01")]
    public void TheSlotListCannotBeChangedThroughACast()
    {
        Assert.False(TeamFixturePaths.Slots is TeamSlot[]);
    }
}
