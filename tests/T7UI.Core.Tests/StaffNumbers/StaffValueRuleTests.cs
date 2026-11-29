// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core.StaffNumbers;

using Xunit;

namespace T7UI.Core.Tests.StaffNumbers;

public sealed class StaffValueRuleTests
{
    [Theory]
    [Trait("req", "REQ-STAFF-01")]
    [Trait("req", "REQ-CORE-06")]
    [InlineData(1)]
    [InlineData(10)]
    [InlineData(20)]
    public void AWholeNumberFromOneToTwentyShowsAsTheNumber(long value)
    {
        StaffValueAction action = StaffValueRule.Decide(StaffValueKind.SignedWhole, value, 0, out int bandInput);

        Assert.Equal(StaffValueAction.ShowNumber, action);
        Assert.Equal((int)value, bandInput);
    }

    [Theory]
    [Trait("req", "REQ-STAFF-01")]
    [Trait("req", "REQ-CORE-06")]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(21)]
    [InlineData(999)]
    public void AWholeNumberOutsideOneToTwentyShowsTheGameWordForItsBand(long value)
    {
        StaffValueAction action = StaffValueRule.Decide(StaffValueKind.SignedWhole, value, 0, out int bandInput);

        Assert.Equal(StaffValueAction.ShowBandWord, action);
        Assert.Equal((int)value, bandInput);
    }

    [Fact]
    [Trait("req", "REQ-CORE-06")]
    public void ZeroIsNeverShownAsANumber()
    {
        Assert.False(StaffValueRule.IsShownAsNumber(0));
        Assert.Equal(StaffValueAction.ShowBandWord, StaffValueRule.Decide(StaffValueKind.SignedWhole, 0, 0, out _));
        Assert.Equal(StaffValueAction.ShowBandWord, StaffValueRule.Decide(StaffValueKind.UnsignedWhole, 0, 0, out _));
    }

    [Theory]
    [Trait("req", "REQ-CORE-06")]
    [InlineData(1UL, StaffValueAction.ShowNumber)]
    [InlineData(20UL, StaffValueAction.ShowNumber)]
    [InlineData(21UL, StaffValueAction.ShowBandWord)]
    public void UnsignedWholeNumbersFollowTheSameRule(ulong value, StaffValueAction expected)
    {
        Assert.Equal(expected, StaffValueRule.Decide(StaffValueKind.UnsignedWhole, 0, value, out int bandInput));
        Assert.Equal((int)value, bandInput);
    }

    [Fact]
    [Trait("req", "REQ-CORE-06")]
    public void HugeValuesAreClampedForTheBandLookup()
    {
        _ = StaffValueRule.Decide(StaffValueKind.SignedWhole, long.MaxValue, 0, out int high);
        _ = StaffValueRule.Decide(StaffValueKind.SignedWhole, long.MinValue, 0, out int low);
        _ = StaffValueRule.Decide(StaffValueKind.UnsignedWhole, 0, ulong.MaxValue, out int unsignedHigh);

        Assert.Equal(int.MaxValue, high);
        Assert.Equal(int.MinValue, low);
        Assert.Equal(int.MaxValue, unsignedHigh);
    }

    [Theory]
    [Trait("req", "REQ-CORE-06")]
    [InlineData(StaffValueKind.Fraction)]
    [InlineData(StaffValueKind.NotANumber)]
    public void AFractionOrANonNumberGoesBackToTheGameBinding(StaffValueKind kind)
    {
        // The same raw value that would show as a number must not show when it is not whole.
        Assert.Equal(StaffValueAction.UseGameBinding, StaffValueRule.Decide(kind, 12, 12, out _));
    }

    [Fact]
    [Trait("req", "REQ-STAFF-06")]
    public void AMissingValueLeavesTheCellAsTheGameShowsIt()
    {
        // A row being recycled can deliver no value; the cell then shows nothing, never a number.
        Assert.Equal(StaffValueAction.LeaveAsShown, StaffValueRule.Decide(StaffValueKind.Missing, 12, 12, out int bandInput));
        Assert.Equal(0, bandInput);
    }

    [Fact]
    [Trait("req", "REQ-CORE-06")]
    public void EveryNumberShownLiesOutsideTheGamesLowestBand()
    {
        // The rule is checked against the game's band ends; the bands are never a word source.
        for (long value = -5; value <= 1_000; value++)
        {
            if (StaffValueRule.IsShownAsNumber(value))
            {
                Assert.NotEqual(0, CoachingRatingBands.BandOf((int)value));
            }
            else if (value <= 0)
            {
                Assert.Equal(0, CoachingRatingBands.BandOf((int)value));
            }
        }
    }

    [Fact]
    [Trait("req", "REQ-STAFF-01")]
    public void ShownNumbersAreExactlyOneToTwenty()
    {
        int shown = 0;
        for (long value = -100; value <= 100; value++)
        {
            if (StaffValueRule.IsShownAsNumber(value))
            {
                shown++;
                Assert.InRange(value, StaffValueRule.Lowest, StaffValueRule.Highest);
            }
        }

        Assert.Equal(20, shown);
    }
}
