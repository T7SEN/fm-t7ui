// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core.TeamFixtures;

using Xunit;

namespace T7UI.Core.Tests.TeamFixtures;

public sealed class TileFitTests
{
    private const double Gap = 8;

    private static readonly double[] TwoTiles = { 100, 100 };
    private static readonly bool[] OneSlot = { true };
    private static readonly bool[] BothOfTwo = { true, true };
    private static readonly bool[] FirstOfTwo = { true, false };
    private static readonly bool[] SecondOfTwo = { false, true };
    private static readonly bool[] AllThree = { true, true, true };
    private static readonly bool[] NoneOfThree = { false, false, false };
    private static readonly bool[] FirstOnly = { true, false, false };
    private static readonly bool[] MiddleOnly = { false, true, false };
    private static readonly bool[] LastOnly = { false, false, true };
    private static readonly bool[] FirstTwo = { true, true, false };
    private static readonly bool[] FirstAndLast = { true, false, true };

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

    [Fact]
    [Trait("req", "REQ-FIX-04")]
    public void MeasuredShowsTheFirstKeptTilesThatFit()
    {
        bool[] show = new bool[3];

        TileFit.Show(measured: true, fit: 1, FirstAndLast, LastOnly, show);

        Assert.Equal(FirstOnly, show);
    }

    [Fact]
    [Trait("req", "REQ-FIX-04")]
    public void MeasuredWithRoomForAllShowsEveryKeptTile()
    {
        bool[] show = new bool[3];

        TileFit.Show(measured: true, fit: 5, FirstAndLast, MiddleOnly, show);

        Assert.Equal(FirstAndLast, show);
    }

    [Fact]
    [Trait("req", "REQ-FIX-04")]
    public void MeasuredWithNoRoomShowsNothing()
    {
        bool[] show = { true, true, true };

        TileFit.Show(measured: true, fit: 0, AllThree, AllThree, show);

        Assert.Equal(NoneOfThree, show);
    }

    [Fact]
    [Trait("req", "REQ-FIX-03")]
    public void NotMeasuredHidesAShownTileThatIsNoLongerKept()
    {
        bool[] show = new bool[2];

        TileFit.Show(measured: false, fit: 2, SecondOfTwo, BothOfTwo, show);

        Assert.Equal(SecondOfTwo, show);
    }

    [Fact]
    [Trait("req", "REQ-FIX-04")]
    public void NotMeasuredShowsNoNewTile()
    {
        bool[] show = new bool[2];

        TileFit.Show(measured: false, fit: 2, BothOfTwo, FirstOfTwo, show);

        Assert.Equal(FirstOfTwo, show);
    }

    [Fact]
    [Trait("req", "REQ-FIX-03")]
    public void NotMeasuredWithNothingKeptHidesEveryTile()
    {
        bool[] show = new bool[3];

        TileFit.Show(measured: false, fit: 0, NoneOfThree, FirstTwo, show);

        Assert.Equal(NoneOfThree, show);
    }

    [Fact]
    [Trait("req", "REQ-FIX-04")]
    public void ListsOfOtherLengthsThrow()
    {
        _ = Assert.Throws<ArgumentException>(() => TileFit.Show(true, 1, OneSlot, BothOfTwo, new bool[1]));
        _ = Assert.Throws<ArgumentException>(() => TileFit.Show(true, 1, OneSlot, OneSlot, new bool[2]));
    }

    [Fact]
    [Trait("req", "REQ-FIX-04")]
    public void NullListsThrow()
    {
        _ = Assert.Throws<ArgumentNullException>(() => TileFit.Show(true, 1, null!, OneSlot, new bool[1]));
        _ = Assert.Throws<ArgumentNullException>(() => TileFit.Show(true, 1, OneSlot, null!, new bool[1]));
        _ = Assert.Throws<ArgumentNullException>(() => TileFit.Show(true, 1, OneSlot, OneSlot, null!));
    }
}
