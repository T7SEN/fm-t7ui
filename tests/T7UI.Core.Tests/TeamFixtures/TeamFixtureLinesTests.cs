// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core.TeamFixtures;

using Xunit;

namespace T7UI.Core.Tests.TeamFixtures;

public sealed class TeamFixtureLinesTests
{
    [Fact]
    [Trait("req", "REQ-FIX-04")]
    public void ShownCountsTiles()
    {
        Assert.Equal("T7UI team-fixtures shown 0 tiles", TeamFixtureLines.Shown(0));
        Assert.Equal("T7UI team-fixtures shown 1 tile", TeamFixtureLines.Shown(1));
        Assert.Equal("T7UI team-fixtures shown 2 tiles", TeamFixtureLines.Shown(2));
    }

    [Fact]
    [Trait("req", "REQ-FIX-05")]
    public void FirstShownSaysTheFeatureWorks()
    {
        Assert.Equal("T7UI team-fixtures first tile shown", TeamFixtureLines.FirstShown());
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
    public void DateBoxWaitingSaysTheTilesWait()
    {
        Assert.Equal("T7UI team-fixtures date box not found yet, tiles wait for it", TeamFixtureLines.DateBoxWaiting());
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
