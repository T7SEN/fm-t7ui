// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core.TeamFixtures;

using Xunit;

namespace T7UI.Core.Tests.TeamFixtures;

public sealed class VenueRuleTests
{
    private const string Own = "Man City U21s";
    private const string Other = "Fulham U21s";

    [Theory]
    [Trait("req", "REQ-FIX-02")]
    [InlineData("1", Own, "1")]
    [InlineData("2", Other, "2")]
    [InlineData("3", Own, "3")]
    [InlineData("3", Other, "3")]
    public void TheVenueShowsWhenTheValuesAgree(string location, string homeTeam, string expectedSide)
    {
        // The opponent's number is its own side of the same match, so our home is its away.
        string opponent = expectedSide switch { "1" => "2", "2" => "1", _ => "3" };

        Assert.True(VenueRule.Holds(location, Own, homeTeam, opponent));
    }

    [Theory]
    [Trait("req", "REQ-FIX-02")]
    [InlineData("1", Other)]
    [InlineData("2", Own)]
    public void AnOldNumberAgainstTheListedHomeTeamDoesNotShow(string location, string homeTeam)
    {
        Assert.False(VenueRule.Holds(location, Own, homeTeam, "1"));
        Assert.False(VenueRule.Holds(location, Own, homeTeam, "2"));
    }

    [Fact]
    [Trait("req", "REQ-FIX-02")]
    public void AnOldNumberInFrontOfANeutralMatchDoesNotShow()
    {
        // Everton at Wembley was listed first, so a number still on 2 agrees with the listed side.
        Assert.False(VenueRule.Holds("2", Own, Other, "3"));
        Assert.False(VenueRule.Holds("1", Own, Own, "3"));
    }

    [Theory]
    [Trait("req", "REQ-FIX-02")]
    [InlineData("1")]
    [InlineData("2")]
    public void AnOldNeutralNumberDoesNotShow(string opponentLocation)
    {
        Assert.False(VenueRule.Holds("3", Own, Own, opponentLocation));
    }

    [Fact]
    [Trait("req", "REQ-FIX-02")]
    public void AnOpponentThatPlaysAnotherTeamFirstDoesNotHideTheVenue()
    {
        Assert.True(VenueRule.Holds("1", Own, Own, "1"));
        Assert.True(VenueRule.Holds("2", Own, Other, "2"));
    }

    [Theory]
    [Trait("req", "REQ-FIX-02")]
    [InlineData(null, Own, Own, "2")]
    [InlineData("", Own, Own, "2")]
    [InlineData("0", Own, Own, "2")]
    [InlineData("4", Own, Own, "2")]
    [InlineData("Home", Own, Own, "2")]
    [InlineData("1", null, Own, "2")]
    [InlineData("1", Own, "", "2")]
    [InlineData("2", Own, null, "1")]
    [InlineData("1", Own, Own, null)]
    [InlineData("1", Own, Own, "")]
    [InlineData("1", Own, Own, "0")]
    [InlineData("3", Own, Own, null)]
    public void AMissingOrUnknownValueDoesNotShow(string? location, string? team, string? homeTeam, string? opponentLocation)
    {
        Assert.False(VenueRule.Holds(location, team, homeTeam, opponentLocation));
    }
}
