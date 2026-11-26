// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core.StaffNumbers;

using Xunit;

namespace T7UI.Core.Tests.StaffNumbers;

public sealed class CoachingRatingBandsTests
{
    [Theory]
    [Trait("req", "REQ-STAFF-01")]
    [InlineData(0, 0)]
    [InlineData(1, 1)]
    [InlineData(3, 1)]
    [InlineData(4, 2)]
    [InlineData(6, 2)]
    [InlineData(7, 3)]
    [InlineData(9, 3)]
    [InlineData(10, 4)]
    [InlineData(11, 4)]
    [InlineData(12, 5)]
    [InlineData(14, 5)]
    [InlineData(15, 6)]
    [InlineData(17, 6)]
    [InlineData(18, 7)]
    [InlineData(19, 7)]
    [InlineData(20, 8)]
    [InlineData(999, 8)]
    public void NumbersFallInTheGamesBands(int value, int band)
    {
        Assert.Equal(band, CoachingRatingBands.BandOf(value));
    }

    [Fact]
    [Trait("req", "REQ-STAFF-01")]
    public void NumbersAboveTheLastBandHaveNoBand()
    {
        Assert.Equal(-1, CoachingRatingBands.BandOf(1000));
    }

    [Theory]
    [Trait("req", "REQ-STAFF-01")]
    [InlineData("coaching-rating-none", 0)]
    [InlineData("coaching-rating-unsuited", 1)]
    [InlineData("coaching-rating-average", 4)]
    [InlineData("coaching-rating-very-good", 6)]
    [InlineData("coaching-rating-elite", 8)]
    public void BandClassesMapToTheirBand(string className, int band)
    {
        Assert.Equal(band, CoachingRatingBands.BandOfClass(className));
        Assert.True(CoachingRatingBands.IsBandClass(className));
    }

    [Theory]
    [Trait("req", "REQ-STAFF-01")]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("body-md")]
    [InlineData("coaching-rating-")]
    [InlineData("coaching-rating-very")]
    [InlineData("coaching-rating-very-good-x")]
    [InlineData("data_display-coaching_ratings-small")]
    public void OtherClassesAreNotBands(string? className)
    {
        Assert.Equal(-1, CoachingRatingBands.BandOfClass(className));
        Assert.False(CoachingRatingBands.IsBandClass(className));
    }

    [Theory]
    [Trait("req", "REQ-CORE-06")]
    [InlineData("12", 12)]
    [InlineData(" 7 ", 7)]
    [InlineData("20", 20)]
    public void WholeNumbersAreRead(string text, int expected)
    {
        Assert.True(CoachingRatingBands.TryParseShown(text, out int value));
        Assert.Equal(expected, value);
    }

    [Theory]
    [Trait("req", "REQ-CORE-06")]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("Average")]
    [InlineData("12.0")]
    [InlineData("-3")]
    [InlineData("1,000")]
    public void AnythingElseIsNotANumber(string? text)
    {
        Assert.False(CoachingRatingBands.TryParseShown(text, out _));
    }

    [Fact]
    [Trait("req", "REQ-STAFF-01")]
    public void ANumberInsideItsBandFits()
    {
        Assert.Equal(BandCheck.Fits, CoachingRatingBands.Check("11", "coaching-rating-average"));
    }

    [Fact]
    [Trait("req", "REQ-STAFF-01")]
    public void ANumberOutsideItsBandIsAMismatch()
    {
        Assert.Equal(BandCheck.Mismatch, CoachingRatingBands.Check("12", "coaching-rating-average"));
    }

    [Fact]
    [Trait("req", "REQ-STAFF-01")]
    public void AWordIsNotANumber()
    {
        Assert.Equal(BandCheck.NotANumber, CoachingRatingBands.Check("Average", "coaching-rating-average"));
    }

    [Fact]
    [Trait("req", "REQ-STAFF-01")]
    public void NoBandClassMeansNothingToCompare()
    {
        Assert.Equal(BandCheck.NoBandClass, CoachingRatingBands.Check("12", null));
    }
}
