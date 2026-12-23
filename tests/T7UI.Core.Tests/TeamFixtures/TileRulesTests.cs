// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core.TeamFixtures;

using Xunit;

namespace T7UI.Core.Tests.TeamFixtures;

public sealed class TileRulesTests
{
    private static readonly TileRead UnderTwentyOnes = new("U21", "FUL U21s", "Home", "Today", "Mon May 5th")
    {
        Team = "Man City U21s",
        Location = "1",
        HomeTeam = "Man City U21s",
        OpponentLocation = "2",
        NoMatch = "No upcoming fixtures",
    };

    private static readonly TileRead UnderEighteens = new("U18", "MID U18s", "Away", "In 5 days", "Sat May 10th")
    {
        Team = "Man City U18s",
        Location = "2",
        HomeTeam = "Middlesbrough U18s",
        OpponentLocation = "1",
        NoMatch = "No upcoming fixtures",
    };

    private static readonly bool[] FirstAndLast = { true, false, true };
    private static readonly bool[] BothOfTwo = { true, true };
    private static readonly bool[] FirstOnly = { true, false };
    private static readonly bool[] SecondOnly = { false, true };

    private static readonly RowPlan Full = new(RowKind.Match, Label: true, Opponent: true, Venue: true, Date: true, Days: true, NoMatch: false);
    private static readonly RowPlan NoMatchRow = new(RowKind.NoMatch, Label: true, Opponent: false, Venue: false, Date: false, Days: false, NoMatch: true);

    [Fact]
    [Trait("req", "REQ-FIX-02")]
    public void ATeamWithANextMatchShowsEveryText()
    {
        RowPlan plan = TileRules.Plan(UnderTwentyOnes, steady: true, hasMatch: true, hasSign: true);

        Assert.Equal(Full, plan);
        Assert.True(plan.IsComplete);
    }

    [Fact]
    [Trait("req", "REQ-FIX-02")]
    public void AMatchNotYetConfirmedShowsWhatWasRead()
    {
        Assert.Equal(Full, TileRules.Plan(UnderTwentyOnes, steady: true, hasMatch: null, hasSign: true));
    }

    [Fact]
    [Trait("req", "REQ-FIX-03")]
    public void AMissingTextIsADashAndTheRowStays()
    {
        Assert.Equal(Full with { Opponent = false }, TileRules.Plan(UnderTwentyOnes with { Opponent = string.Empty }, true, true, hasSign: true));
        Assert.Equal(Full with { Date = false }, TileRules.Plan(UnderTwentyOnes with { Date = null }, true, true, hasSign: true));
        Assert.Equal(Full with { Days = false }, TileRules.Plan(UnderTwentyOnes with { Days = "  " }, true, true, hasSign: true));
        Assert.Equal(Full with { Venue = false }, TileRules.Plan(UnderTwentyOnes with { Venue = null }, true, true, hasSign: true));
        Assert.Equal(Full with { Label = false }, TileRules.Plan(UnderTwentyOnes with { Label = null }, true, true, hasSign: true));
        Assert.False(TileRules.Plan(UnderTwentyOnes with { Opponent = string.Empty }, true, true, hasSign: true).IsComplete);
    }

    [Fact]
    [Trait("req", "REQ-FIX-02")]
    public void ADateTheGameDidNotFormatIsADash()
    {
        Assert.Equal(Full with { Date = false }, TileRules.Plan(UnderTwentyOnes with { Date = "[%date#1-short_day_month]" }, true, true, hasSign: true));
    }

    [Fact]
    [Trait("req", "REQ-FIX-02")]
    public void AVenueThatDoesNotFitTheMatchIsADash()
    {
        Assert.Equal(Full with { Venue = false }, TileRules.Plan(UnderTwentyOnes with { Location = "2", Venue = "Away" }, true, true, hasSign: true));
    }

    [Fact]
    [Trait("req", "REQ-FIX-02")]
    public void AVenueWaitsUntilTheMatchHoldsForAStep()
    {
        Assert.Equal(Full with { Venue = false }, TileRules.Plan(UnderTwentyOnes, steady: false, hasMatch: true, hasSign: true));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(null)]
    [Trait("req", "REQ-FIX-02")]
    public void TheDaysWaitWhileTheMatchHasNoSign(bool? hasMatch)
    {
        // After a last match the days text counts from 1 January. The sign empties at its next bind.
        TileRead over = UnderEighteens with { Days = "In 138 days" };

        Assert.Equal(Full with { Days = false }, TileRules.Plan(over, true, hasMatch, hasSign: false));
    }

    [Fact]
    [Trait("req", "REQ-FIX-03")]
    public void ATeamWithNoMatchLeftSaysSo()
    {
        // The game keeps the last match's texts and the days keep counting (5 June 2036).
        TileRead old = UnderEighteens with { Days = "In 156 days", Location = string.Empty };

        RowPlan plan = TileRules.Plan(old, true, hasMatch: false, hasSign: false);

        Assert.Equal(NoMatchRow, plan);
        Assert.True(plan.IsComplete);
    }

    [Fact]
    [Trait("req", "REQ-FIX-03")]
    public void ATeamWithNoMatchAndNoTextForItShowsADash()
    {
        RowPlan plan = TileRules.Plan(UnderEighteens with { Location = null, NoMatch = null }, true, hasMatch: false, hasSign: false);

        Assert.Equal(NoMatchRow with { NoMatch = false }, plan);
        Assert.False(plan.IsComplete);
    }

    [Theory]
    [Trait("req", "REQ-FIX-03")]
    [InlineData(null)]
    [InlineData("")]
    public void ATeamWithoutItsFullNameAndAMatchHasNoRow(string? team)
    {
        // The manager resigned: the short name and the last match stay on screen (13 August 2026).
        TileRead old = UnderEighteens with { Team = team, Location = string.Empty };

        Assert.Equal(RowKind.None, TileRules.Plan(old, true, hasMatch: false, hasSign: false).Kind);
    }

    [Fact]
    [Trait("req", "REQ-FIX-03")]
    public void AGoneMatchWithAnOldLocationShowsDashes()
    {
        // On a holiday the location stays while the match is gone, so nothing in the row is sure.
        RowPlan plan = TileRules.Plan(UnderEighteens, true, hasMatch: false, hasSign: false);

        Assert.Equal(new RowPlan(RowKind.Match, true, false, false, false, false, false), plan);
    }

    [Fact]
    [Trait("req", "REQ-FIX-01")]
    public void NoTeamGivesNoRow()
    {
        Assert.Equal(RowKind.None, TileRules.Plan(null, true, null, hasSign: false).Kind);
        Assert.Equal(RowKind.None, TileRules.Plan(new TileRead(null, null, null, null, null) { NoMatch = "No upcoming fixtures" }, true, false, hasSign: false).Kind);
        Assert.False(TileRules.Plan(null, true, null, hasSign: false).IsComplete);
    }

    [Fact]
    [Trait("req", "REQ-FIX-03")]
    public void TheDashRowIsNotComplete()
    {
        Assert.Equal(RowKind.Empty, RowPlan.DashRow.Kind);
        Assert.False(RowPlan.DashRow.IsComplete);
    }

    [Fact]
    [Trait("req", "REQ-FIX-03")]
    public void TheSameTeamInTwoSlotsShowsOnce()
    {
        bool[] kept = new bool[3];

        // The second slot's days differ for a step while the game changes both.
        TileRules.Distinct(new TileRead?[] { UnderTwentyOnes, UnderTwentyOnes with { Days = "Tomorrow" }, UnderEighteens }, new[] { Full, Full, Full }, kept);

        Assert.Equal(FirstAndLast, kept);
    }

    [Fact]
    [Trait("req", "REQ-FIX-03")]
    public void TwoTeamsWithNoMatchBothShow()
    {
        bool[] kept = new bool[2];

        TileRules.Distinct(new TileRead?[] { UnderTwentyOnes, UnderEighteens with { Label = "U21" } }, new[] { NoMatchRow, NoMatchRow }, kept);

        Assert.Equal(BothOfTwo, kept);
    }

    [Fact]
    [Trait("req", "REQ-FIX-03")]
    public void WithoutTeamNamesTheTextsDecide()
    {
        bool[] kept = new bool[2];
        TileRead unnamed = UnderTwentyOnes with { Team = null };

        TileRules.Distinct(new TileRead?[] { unnamed, unnamed }, new[] { Full, Full }, kept);
        Assert.Equal(FirstOnly, kept);

        TileRules.Distinct(new TileRead?[] { unnamed, unnamed with { Opponent = "COV U21s" } }, new[] { Full, Full }, kept);
        Assert.Equal(BothOfTwo, kept);
    }

    [Fact]
    [Trait("req", "REQ-FIX-03")]
    public void ASlotWithNoRowNeverHidesTheNextOne()
    {
        bool[] kept = { true, false };

        TileRules.Distinct(new TileRead?[] { UnderTwentyOnes, UnderTwentyOnes }, new[] { default, Full }, kept);

        Assert.Equal(SecondOnly, kept);
    }

    [Fact]
    [Trait("req", "REQ-FIX-03")]
    public void DistinctChecksItsLists()
    {
        _ = Assert.Throws<ArgumentException>(() => TileRules.Distinct(new TileRead?[1], new RowPlan[1], new bool[2]));
        _ = Assert.Throws<ArgumentException>(() => TileRules.Distinct(new TileRead?[1], new RowPlan[2], new bool[1]));
        _ = Assert.Throws<ArgumentNullException>(() => TileRules.Distinct(null!, new RowPlan[1], new bool[1]));
        _ = Assert.Throws<ArgumentNullException>(() => TileRules.Distinct(new TileRead?[1], null!, new bool[1]));
        _ = Assert.Throws<ArgumentNullException>(() => TileRules.Distinct(new TileRead?[1], new RowPlan[1], null!));
    }

    [Fact]
    [Trait("req", "REQ-FIX-02")]
    public void TheMatchIsTheSameWhileOnlyTheDaysChange()
    {
        Assert.True(TileRules.SameMatch(UnderTwentyOnes, UnderTwentyOnes with { Days = "Tomorrow" }));
        Assert.False(TileRules.SameMatch(UnderTwentyOnes, null));
        Assert.False(TileRules.SameMatch(UnderTwentyOnes, UnderTwentyOnes with { Opponent = "COV U21s" }));
        Assert.False(TileRules.SameMatch(UnderTwentyOnes, UnderTwentyOnes with { Date = "Tue May 6th" }));
        Assert.False(TileRules.SameMatch(UnderTwentyOnes, UnderTwentyOnes with { Venue = "Away" }));
        Assert.False(TileRules.SameMatch(UnderTwentyOnes, UnderTwentyOnes with { Team = "x" }));
        Assert.False(TileRules.SameMatch(UnderTwentyOnes, UnderTwentyOnes with { Location = "2" }));
        Assert.False(TileRules.SameMatch(UnderTwentyOnes, UnderTwentyOnes with { HomeTeam = "x" }));
        Assert.False(TileRules.SameMatch(UnderTwentyOnes, UnderTwentyOnes with { OpponentLocation = "1" }));
    }

    [Fact]
    [Trait("req", "REQ-FIX-03")]
    public void TheEmptyTextsOfAMatchAreListed()
    {
        List<TilePart> parts = new();

        TileRules.EmptyParts(UnderTwentyOnes with { Opponent = string.Empty, OpponentLocation = null }, hasMatch: true, dateReady: true, parts);
        Assert.Equal(new[] { TilePart.Opponent, TilePart.OpponentLocation }, parts);

        TileRules.EmptyParts(UnderTwentyOnes, true, true, parts);
        Assert.Empty(parts);
    }

    [Fact]
    [Trait("req", "REQ-FIX-03")]
    public void ATeamWithNothingOrNoMatchHasNoTextToTryAgain()
    {
        List<TilePart> parts = new();

        TileRules.EmptyParts(UnderTwentyOnes with { Opponent = null }, hasMatch: false, dateReady: true, parts);
        Assert.Empty(parts);

        TileRules.EmptyParts(new TileRead("U21", null, null, null, null) { Team = "x" }, null, true, parts);
        Assert.Empty(parts);

        // The sign of a match counts on its own: a bar built right after a match had no match text.
        TileRules.EmptyParts(new TileRead("U21", null, "Away", null, null) { Team = "x", Location = "2" }, true, true, parts);
        Assert.Equal(new[] { TilePart.Opponent, TilePart.Days, TilePart.Date, TilePart.HomeTeam, TilePart.OpponentLocation }, parts);
    }

    [Fact]
    [Trait("req", "REQ-FIX-02")]
    public void ADateWithNoBindingYetIsNotTriedAgain()
    {
        List<TilePart> parts = new();

        TileRules.EmptyParts(UnderTwentyOnes with { Date = null }, true, dateReady: false, parts);
        Assert.Empty(parts);

        TileRules.EmptyParts(UnderTwentyOnes with { Date = null }, true, dateReady: true, parts);
        Assert.Equal(new[] { TilePart.Date }, parts);
    }
}
