// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core.MatchTiles;
using T7UI.Core.Squad;

using Xunit;

namespace T7UI.Core.Tests.MatchTiles;

public sealed class MatchTileValueRuleTests
{
    [Theory]
    [Trait("req", "REQ-MATCH-01")]
    [InlineData(0)]
    [InlineData(50)]
    [InlineData(71)]
    [InlineData(100)]
    public void AWholeConditionFrom0To100IsANumber(long value)
    {
        Assert.Equal(SquadDisplay.Number, MatchTileValueRule.Decide(hasValue: true, isWhole: true, value, gameShowsOtherIcon: false));
    }

    [Theory]
    [Trait("req", "REQ-MATCH-01")]
    [InlineData(-1)]
    [InlineData(101)]
    [InlineData(long.MinValue)]
    [InlineData(long.MaxValue)]
    public void AValueOutsideTheScaleKeepsTheGameIcon(long value)
    {
        Assert.Equal(SquadDisplay.GameIcon, MatchTileValueRule.Decide(hasValue: true, isWhole: true, value, gameShowsOtherIcon: false));
    }

    [Fact]
    [Trait("req", "REQ-MATCH-01")]
    public void AnInjuredPlayerKeepsTheGameIconEvenWithANormalCondition()
    {
        // Dump 180310: an injured player's switch shows the injury image while the condition is in the 66 to 75 band.
        Assert.Equal(SquadDisplay.GameIcon, MatchTileValueRule.Decide(hasValue: true, isWhole: true, 71, gameShowsOtherIcon: true));
    }

    [Fact]
    [Trait("req", "REQ-CORE-06")]
    public void NoValueYetKeepsTheGameIcon()
    {
        Assert.Equal(SquadDisplay.GameIcon, MatchTileValueRule.Decide(hasValue: false, isWhole: true, 80, gameShowsOtherIcon: false));
    }

    [Fact]
    [Trait("req", "REQ-CORE-06")]
    public void AValueThatIsNotWholeKeepsTheGameIcon()
    {
        Assert.Equal(SquadDisplay.GameIcon, MatchTileValueRule.Decide(hasValue: true, isWhole: false, 80, gameShowsOtherIcon: false));
    }

    [Theory]
    [Trait("req", "REQ-MATCH-01")]
    [InlineData(0, "0%")]
    [InlineData(7, "7%")]
    [InlineData(85, "85%")]
    [InlineData(100, "100%")]
    public void TheTextIsTheGamesPercentForm(int value, string expected)
    {
        Assert.Equal(expected, MatchTileValueRule.Text(value));
    }

    [Fact]
    [Trait("req", "REQ-PERF-01")]
    public void TheTextIsTheSameInstanceEveryTime()
    {
        Assert.Same(MatchTileValueRule.Text(64), MatchTileValueRule.Text(64));
    }

    [Fact]
    [Trait("req", "REQ-MATCH-01")]
    public void EveryValueShownAsANumberHasAText()
    {
        for (long value = -5; value <= 105; value++)
        {
            if (MatchTileValueRule.Decide(hasValue: true, isWhole: true, value, gameShowsOtherIcon: false) == SquadDisplay.Number)
            {
                Assert.False(string.IsNullOrEmpty(MatchTileValueRule.Text((int)value)));
            }
        }
    }
}
