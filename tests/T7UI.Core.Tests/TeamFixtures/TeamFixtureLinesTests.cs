// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core.TeamFixtures;

using Xunit;

namespace T7UI.Core.Tests.TeamFixtures;

public sealed class TeamFixtureLinesTests
{
    [Fact]
    [Trait("req", "REQ-FIX-04")]
    public void ShownCountsRows()
    {
        Assert.Equal("T7UI team-fixtures shown 0 rows", TeamFixtureLines.Shown(0));
        Assert.Equal("T7UI team-fixtures shown 1 row", TeamFixtureLines.Shown(1));
        Assert.Equal("T7UI team-fixtures shown 2 rows", TeamFixtureLines.Shown(2));
    }

    [Fact]
    [Trait("req", "REQ-FIX-05")]
    public void FirstShownSaysTheFeatureWorks()
    {
        Assert.Equal("T7UI team-fixtures first row shown", TeamFixtureLines.FirstShown());
    }

    [Theory]
    [Trait("req", "REQ-FIX-03")]
    [InlineData(TeamSlot.Reserves, "T7UI team-fixtures reserves not read: the club has no such team, or a game update changed its data")]
    [InlineData(TeamSlot.TopYouth, "T7UI team-fixtures top-youth not read: the club has no such team, or a game update changed its data")]
    [InlineData(TeamSlot.NextYouth, "T7UI team-fixtures next-youth not read: the club has no such team, or a game update changed its data")]
    public void NothingReadNamesTheSlot(TeamSlot slot, string line)
    {
        Assert.Equal(line, TeamFixtureLines.NothingRead(slot));
    }

    [Fact]
    [Trait("req", "REQ-FIX-03")]
    public void NothingReadOfAnUnknownSlotThrows()
    {
        _ = Assert.Throws<ArgumentOutOfRangeException>(() => TeamFixtureLines.NothingRead((TeamSlot)7));
    }

    [Fact]
    [Trait("req", "REQ-FIX-02")]
    public void DateRouteFailedNamesReason()
    {
        Assert.Equal("T7UI team-fixtures date not formatted: x", TeamFixtureLines.DateRouteFailed("x"));
    }

    [Fact]
    [Trait("req", "REQ-FIX-02")]
    public void AReasonIsCutToOneBoundedLine()
    {
        string line = TeamFixtureLines.DateRouteFailed("first\nsecond " + new string('r', 2000));

        Assert.StartsWith("T7UI team-fixtures date not formatted: first second r", line, StringComparison.Ordinal);
        Assert.DoesNotContain('\n', line);
        Assert.True(line.Length <= "T7UI team-fixtures date not formatted: ".Length + 300, line.Length.ToString(System.Globalization.CultureInfo.InvariantCulture));
    }

    [Fact]
    [Trait("req", "REQ-FIX-02")]
    public void AMissingReasonStillMakesALine()
    {
        Assert.Equal("T7UI team-fixtures date not formatted: unknown", TeamFixtureLines.DateRouteFailed(null));
        Assert.Equal("T7UI team-fixtures date not formatted: unknown", TeamFixtureLines.DateRouteFailed("  "));
    }

    [Fact]
    [Trait("req", "REQ-FIX-02")]
    public void DateBoxWaitingSaysTheDatesWait()
    {
        Assert.Equal("T7UI team-fixtures date box not found yet, the dates wait for it", TeamFixtureLines.DateBoxWaiting());
    }

    [Fact]
    [Trait("req", "REQ-FIX-05")]
    public void BoundAgainNamesTheTeamAndItsEmptyTexts()
    {
        Assert.Equal("T7UI team-fixtures top-youth opponent empty, bound again", TeamFixtureLines.BoundAgain(TeamSlot.TopYouth, new[] { TilePart.Opponent }));
        Assert.Equal("T7UI team-fixtures reserves opponent, days, home team, opponent location empty, bound again", TeamFixtureLines.BoundAgain(TeamSlot.Reserves, new[] { TilePart.Opponent, TilePart.Days, TilePart.HomeTeam, TilePart.OpponentLocation }));
    }

    [Fact]
    [Trait("req", "REQ-FIX-05")]
    public void NoRoomSaysTheBarIsFull()
    {
        Assert.Equal("T7UI team-fixtures no room for a row in the top bar", TeamFixtureLines.NoRoom());
    }

    [Fact]
    [Trait("req", "REQ-FIX-05")]
    public void NoFullRowNamesWhatIsMissing()
    {
        RowPlan row = new(RowKind.Match, Label: true, Opponent: false, Venue: false, Date: true, Days: true, NoMatch: false);
        string gaps = TeamFixtureLines.Gaps(new[] { default, row, row with { Opponent = true, Venue = true, Date = false } });

        Assert.Equal("top-youth opponent, venue; next-youth date", gaps);
        Assert.Equal("T7UI team-fixtures no full row for 10 seconds: top-youth opponent, venue; next-youth date", TeamFixtureLines.NoFullRow(gaps));
    }

    [Fact]
    [Trait("req", "REQ-FIX-05")]
    public void NoFullRowWithNoTeamSaysSo()
    {
        Assert.Equal("no team read", TeamFixtureLines.Gaps(new[] { RowPlan.DashRow, default, default }));
        Assert.Equal("top-youth text for no match", TeamFixtureLines.Gaps(new[] { default, new RowPlan(RowKind.NoMatch, true, false, false, false, false, false), default }));
    }

    [Fact]
    [Trait("req", "REQ-FIX-05")]
    public void NoMatchTextFailedNamesTheReasonOnOneLine()
    {
        Assert.Equal("T7UI team-fixtures text for no match not made: a b", TeamFixtureLines.NoMatchTextFailed("a\nb"));
        Assert.Equal("T7UI team-fixtures text for no match not made: unknown", TeamFixtureLines.NoMatchTextFailed(null));
    }

    [Fact]
    [Trait("req", "REQ-FIX-05")]
    public void TheDebugFactHoldsEveryTextOfATeam()
    {
        // The game's names carry markup, which would push the end of the line past its limit.
        TileRead read = new("U21", "<color=\"#FFFFFF\"><link=\"0\"><style=\"Norml\">FUL U21s</style></link></color>", "Home", "Today", null)
        {
            Team = "Man City U21s",
            Location = "1",
            HomeTeam = "Man City U21s",
            OpponentLocation = "2",
            NoMatch = string.Empty,
        };

        Assert.Equal(
            "top-youth label \"U21\", opponent \"FUL U21s\", venue \"Home\", days \"Today\", date none, name \"Man City U21s\", location \"1\", home team \"Man City U21s\", opponent location \"2\", no match \"\", sign \"A\", has match yes, row Match, dashes date",
            TeamFixtureLines.Texts(TeamSlot.TopYouth, read, "A", true, new RowPlan(RowKind.Match, true, true, true, false, true, false)));
        Assert.EndsWith("sign none, has match unknown, row None", TeamFixtureLines.Texts(TeamSlot.Reserves, new TileRead(null, null, null, null, null), null, null, default), StringComparison.Ordinal);
    }

    [Fact]
    [Trait("req", "REQ-CORE-03")]
    public void EveryLineStartsWithTheFeature()
    {
        string[] lines =
        {
            TeamFixtureLines.Shown(3),
            TeamFixtureLines.FirstShown(),
            TeamFixtureLines.DateRouteFailed("reason"),
            TeamFixtureLines.DateBoxWaiting(),
            TeamFixtureLines.NothingRead(TeamSlot.TopYouth),
            TeamFixtureLines.BoundAgain(TeamSlot.TopYouth, new[] { TilePart.Date }),
            TeamFixtureLines.NoRoom(),
            TeamFixtureLines.NoFullRow(TeamFixtureLines.NotMeasured),
            TeamFixtureLines.NoFullRow(TeamFixtureLines.OutOfRoom),
            TeamFixtureLines.NoMatchTextFailed("reason"),
        };

        foreach (string line in lines)
        {
            Assert.StartsWith(TeamFixtureLines.Prefix + " ", line, StringComparison.Ordinal);
            Assert.DoesNotContain('\n', line);
        }

        Assert.Equal("T7UI team-fixtures", TeamFixtureLines.Prefix);
        Assert.Equal("team-fixtures", TeamFixtureLines.FeatureId);
    }

    [Fact]
    [Trait("req", "REQ-FIX-05")]
    public void TheSizesLineSaysWhichPlaceHasNone()
    {
        double[] widths = { 24.4, 112.6, 0, double.NaN };

        Assert.Equal("next-youth widths 24, 113, none, none; height 21", TeamFixtureLines.Sizes(TeamSlot.NextYouth, widths, 21));
    }
}
