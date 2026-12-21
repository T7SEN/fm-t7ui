// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core.TeamFixtures;

using Xunit;

namespace T7UI.Core.Tests.TeamFixtures;

public sealed class TileFitTests
{
    private const double Gap = 8;

    private static readonly double[] TwoTiles = { 100, 100 };

    [Fact]
    [Trait("req", "REQ-FIX-04")]
    public void AllFit()
    {
        Assert.Equal(2, TileFit.Count(300, TwoTiles, Gap));
    }

    [Fact]
    [Trait("req", "REQ-FIX-04")]
    public void ExactFit()
    {
        Assert.Equal(2, TileFit.Count(208, TwoTiles, Gap));
    }

    [Fact]
    [Trait("req", "REQ-FIX-04")]
    public void DropsFromTheLast()
    {
        Assert.Equal(1, TileFit.Count(207, TwoTiles, Gap));
    }

    [Fact]
    [Trait("req", "REQ-FIX-04")]
    public void ThreeTilesDropOneAtATime()
    {
        double[] three = { 100, 90, 80 };

        Assert.Equal(3, TileFit.Count(286, three, Gap));
        Assert.Equal(2, TileFit.Count(285, three, Gap));
        Assert.Equal(2, TileFit.Count(198, three, Gap));
        Assert.Equal(1, TileFit.Count(197, three, Gap));
    }

    [Fact]
    [Trait("req", "REQ-FIX-04")]
    public void FirstTooWide()
    {
        Assert.Equal(0, TileFit.Count(50, new double[] { 100, 20 }, Gap));
    }

    [Theory]
    [Trait("req", "REQ-FIX-04")]
    [InlineData(0)]
    [InlineData(-5)]
    [InlineData(double.NaN)]
    [InlineData(double.NegativeInfinity)]
    public void NoRoom(double room)
    {
        Assert.Equal(0, TileFit.Count(room, TwoTiles, Gap));
    }

    [Fact]
    [Trait("req", "REQ-FIX-04")]
    public void NoTiles()
    {
        Assert.Equal(0, TileFit.Count(300, Array.Empty<double>(), Gap));
    }

    // A width of 0, NaN, below 0 or infinite is not a real measure (a full tile is never 0 wide), so
    // that tile and every tile after it stay out.
    [Theory]
    [Trait("req", "REQ-FIX-04")]
    [InlineData(0)]
    [InlineData(double.NaN)]
    [InlineData(-1)]
    [InlineData(double.PositiveInfinity)]
    public void AnUnmeasuredTileStopsTheRow(double width)
    {
        Assert.Equal(1, TileFit.Count(1000, new[] { 100, width, 50 }, Gap));
    }

    // The gap is the plugin's own constant. A gap below 0 or NaN counts as no gap, so a bad value
    // never fits more tiles in.
    [Theory]
    [Trait("req", "REQ-FIX-04")]
    [InlineData(double.NaN)]
    [InlineData(-8)]
    public void ABadGapCountsAsNoGap(double gap)
    {
        Assert.Equal(2, TileFit.Count(200, TwoTiles, gap));
        Assert.Equal(1, TileFit.Count(199, TwoTiles, gap));
    }

    [Fact]
    [Trait("req", "REQ-FIX-04")]
    public void NullWidthsThrow()
    {
        _ = Assert.Throws<ArgumentNullException>(() => TileFit.Count(300, null!, Gap));
    }
}
