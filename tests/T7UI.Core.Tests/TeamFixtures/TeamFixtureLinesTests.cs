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
    [InlineData(TeamSlot.Reserves, "T7UI team-fixtures reserves not read: the club has no such team, the team has no next match, or a game update changed its data")]
    [InlineData(TeamSlot.TopYouth, "T7UI team-fixtures top-youth not read: the club has no such team, the team has no next match, or a game update changed its data")]
    [InlineData(TeamSlot.NextYouth, "T7UI team-fixtures next-youth not read: the club has no such team, the team has no next match, or a game update changed its data")]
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
    public void DateNotFilledNamesTheFormat()
    {
        // The feature table writes it as "T7UI team-fixtures disabled: " and this reason.
        Assert.Equal("the date format [%date#1-short_day_month] gave no date", TeamFixtureLines.DateNotFilled("[%date#1-short_day_month]"));
    }

    [Fact]
    [Trait("req", "REQ-FIX-02")]
    public void DateBoxWaitingSaysTheRowsWait()
    {
        Assert.Equal("T7UI team-fixtures date box not found yet, rows wait for it", TeamFixtureLines.DateBoxWaiting());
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
        };

        foreach (string line in lines)
        {
            Assert.StartsWith(TeamFixtureLines.Prefix + " ", line, StringComparison.Ordinal);
            Assert.DoesNotContain('\n', line);
        }

        Assert.Equal("T7UI team-fixtures", TeamFixtureLines.Prefix);
        Assert.Equal("team-fixtures", TeamFixtureLines.FeatureId);
    }
}
