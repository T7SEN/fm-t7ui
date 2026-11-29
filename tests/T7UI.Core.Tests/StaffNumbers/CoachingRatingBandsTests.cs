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
}
