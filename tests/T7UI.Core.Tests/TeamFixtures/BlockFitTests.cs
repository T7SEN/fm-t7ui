// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core.TeamFixtures;

using Xunit;

namespace T7UI.Core.Tests.TeamFixtures;

public sealed class BlockFitTests
{
    private const double RowHeight = 20;
    private const double ColumnGap = 8;
    private const double PadX = 16;
    private const double PadY = 8;

    // Four widths per row: team, opponent, date, days.
    private static readonly double[] OneRow = { 40, 90, 60, 60 };
    private static readonly double[] TwoRows = { 40, 90, 60, 60, 40, 85, 58, 60 };
    private static readonly double[] WiderSecondOpponent = { 40, 90, 60, 60, 40, 120, 58, 60 };
    private static readonly double[] ThreeRows = { 40, 90, 60, 60, 40, 85, 58, 60, 40, 80, 58, 60 };
    private static readonly double[] SecondRowNotMeasured = { 40, 90, 60, 60, 40, double.NaN, 58, 60 };
    private static readonly double[] FirstRowZeroWide = { 0, 90, 60, 60 };
    private static readonly double[] SecondRowInfinite = { 40, 90, 60, 60, 40, 85, double.PositiveInfinity, 60 };
    private static readonly double[] NotWholeRows = { 1, 2, 3, 4, 5 };
    private static readonly double[] WideInDifferentColumns = { 100, 10, 10, 10, 10, 100, 10, 10 };
    private static readonly double[] NegativeWidth = { 40, -1, 60, 60 };
    private static readonly double[] NegativeInfiniteWidth = { 40, double.NegativeInfinity, 60, 60 };
    private static readonly double[] RealRowAfterABadOne = { 40, double.NaN, 60, 60, 40, 85, 58, 60 };
    private static readonly double[] Heights = { 18, double.NaN, 21, -1, double.PositiveInfinity };
    private static readonly double[] NoRealHeight = { double.NaN, 0, -3, double.NegativeInfinity };

    [Fact]
    [Trait("req", "REQ-FIX-04")]
    public void TwoRowsThatFitBothShow()
    {
        // Width 16 + 40 + 90 + 60 + 60 + 24 = 290, height 8 + 40 = 48.
        Assert.Equal(2, BlockFit.Count(302, 63, TwoRows, RowHeight, ColumnGap, PadX, PadY));
    }

    [Fact]
    [Trait("req", "REQ-FIX-04")]
    public void AColumnTakesItsWidestRow()
    {
        // The second row widens the opponent column to 120: 320 is more than 302.
        Assert.Equal(1, BlockFit.Count(302, 63, WiderSecondOpponent, RowHeight, ColumnGap, PadX, PadY));
    }

    [Fact]
    [Trait("req", "REQ-FIX-04")]
    public void TheBoxIsTheSumOfEachColumnsWidestRow()
    {
        // Each row alone is 16 + 130 + 24 = 170 wide, but together the team and opponent columns
        // are both 100 wide: 16 + 220 + 24 = 260.
        Assert.Equal(1, BlockFit.Count(200, 63, WideInDifferentColumns, RowHeight, ColumnGap, PadX, PadY));
        Assert.Equal(2, BlockFit.Count(260, 63, WideInDifferentColumns, RowHeight, ColumnGap, PadX, PadY));
    }

    [Fact]
    [Trait("req", "REQ-FIX-04")]
    public void AThirdRowTallerThanTheRoomDrops()
    {
        // Three rows need 8 + 60 = 68, more than 63.
        Assert.Equal(2, BlockFit.Count(400, 63, ThreeRows, RowHeight, ColumnGap, PadX, PadY));
    }

    [Fact]
    [Trait("req", "REQ-FIX-04")]
    public void ExactFitCounts()
    {
        // The second row is narrower, so the box is 290 wide with one row or with two.
        Assert.Equal(2, BlockFit.Count(290, 48, TwoRows, RowHeight, ColumnGap, PadX, PadY));
        Assert.Equal(0, BlockFit.Count(289, 48, TwoRows, RowHeight, ColumnGap, PadX, PadY));
        Assert.Equal(1, BlockFit.Count(290, 47, TwoRows, RowHeight, ColumnGap, PadX, PadY));
    }

    [Fact]
    [Trait("req", "REQ-FIX-04")]
    public void AWidthThatIsNotRealStopsTheCount()
    {
        Assert.Equal(1, BlockFit.Count(400, 63, SecondRowNotMeasured, RowHeight, ColumnGap, PadX, PadY));
        Assert.Equal(0, BlockFit.Count(400, 63, FirstRowZeroWide, RowHeight, ColumnGap, PadX, PadY));
        Assert.Equal(1, BlockFit.Count(400, 63, SecondRowInfinite, RowHeight, ColumnGap, PadX, PadY));
        Assert.Equal(0, BlockFit.Count(400, 63, NegativeWidth, RowHeight, ColumnGap, PadX, PadY));
        Assert.Equal(0, BlockFit.Count(400, 63, NegativeInfiniteWidth, RowHeight, ColumnGap, PadX, PadY));
    }

    [Fact]
    [Trait("req", "REQ-FIX-04")]
    public void ARealRowAfterABadOneStillDoesNotCount()
    {
        Assert.Equal(0, BlockFit.Count(400, 63, RealRowAfterABadOne, RowHeight, ColumnGap, PadX, PadY));
    }

    [Fact]
    [Trait("req", "REQ-FIX-04")]
    public void AnInfiniteRoomFitsEveryRowTheHeightAllows()
    {
        Assert.Equal(2, BlockFit.Count(double.PositiveInfinity, 63, ThreeRows, RowHeight, ColumnGap, PadX, PadY));
        Assert.Equal(3, BlockFit.Count(double.PositiveInfinity, double.PositiveInfinity, ThreeRows, RowHeight, ColumnGap, PadX, PadY));
    }

    [Fact]
    [Trait("req", "REQ-FIX-04")]
    public void AnInfiniteGapOrPaddingFitsNothing()
    {
        Assert.Equal(0, BlockFit.Count(400, 63, OneRow, RowHeight, double.PositiveInfinity, PadX, PadY));
        Assert.Equal(0, BlockFit.Count(400, 63, OneRow, RowHeight, ColumnGap, double.PositiveInfinity, PadY));
        Assert.Equal(0, BlockFit.Count(400, 63, OneRow, RowHeight, ColumnGap, PadX, double.PositiveInfinity));
    }

    [Theory]
    [Trait("req", "REQ-FIX-04")]
    [InlineData(0, 63, 20)]
    [InlineData(double.NaN, 63, 20)]
    [InlineData(-5, 63, 20)]
    [InlineData(302, 0, 20)]
    [InlineData(302, double.NaN, 20)]
    [InlineData(302, 63, double.NaN)]
    [InlineData(302, 63, 0)]
    [InlineData(302, 63, -20)]
    public void NoRoomOrNoRowHeightFitsNothing(double roomWidth, double roomHeight, double rowHeight)
    {
        Assert.Equal(0, BlockFit.Count(roomWidth, roomHeight, OneRow, rowHeight, ColumnGap, PadX, PadY));
    }

    [Fact]
    [Trait("req", "REQ-FIX-04")]
    public void AGapOrPaddingBelowZeroOrNaNCountsAsNone()
    {
        Assert.Equal(1, BlockFit.Count(250, 20, OneRow, RowHeight, -5, double.NaN, -1));
        Assert.Equal(0, BlockFit.Count(249, 20, OneRow, RowHeight, -5, double.NaN, -1));
    }

    [Fact]
    [Trait("req", "REQ-FIX-04")]
    public void NoRowsFitNothing()
    {
        Assert.Equal(0, BlockFit.Count(302, 63, Array.Empty<double>(), RowHeight, ColumnGap, PadX, PadY));
    }

    [Fact]
    [Trait("req", "REQ-FIX-04")]
    public void WidthsThatAreNotWholeRowsThrow()
    {
        _ = Assert.Throws<ArgumentException>(() => BlockFit.Count(302, 63, NotWholeRows, RowHeight, ColumnGap, PadX, PadY));
    }

    [Fact]
    [Trait("req", "REQ-FIX-04")]
    public void NullWidthsThrow()
    {
        _ = Assert.Throws<ArgumentNullException>(() => BlockFit.Count(302, 63, null!, RowHeight, ColumnGap, PadX, PadY));
    }

    [Fact]
    [Trait("req", "REQ-PERF-01")]
    public void CountAllocatesNothing()
    {
        _ = BlockFit.Count(400, 63, ThreeRows, RowHeight, ColumnGap, PadX, PadY);

        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 100; i++)
        {
            _ = BlockFit.Count(400, 63, ThreeRows, RowHeight, ColumnGap, PadX, PadY);
        }

        Assert.Equal(before, GC.GetAllocatedBytesForCurrentThread());
    }

    [Fact]
    [Trait("req", "REQ-FIX-04")]
    public void TheRowHeightIsTheTallestRealHeight()
    {
        Assert.Equal(21, BlockFit.RowHeight(Heights));
    }

    [Fact]
    [Trait("req", "REQ-FIX-04")]
    public void NoRealHeightGivesNaN()
    {
        Assert.True(double.IsNaN(BlockFit.RowHeight(Array.Empty<double>())));
        Assert.True(double.IsNaN(BlockFit.RowHeight(NoRealHeight)));
    }

    [Fact]
    [Trait("req", "REQ-FIX-04")]
    public void NullHeightsThrow()
    {
        _ = Assert.Throws<ArgumentNullException>(() => BlockFit.RowHeight(null!));
    }

    [Fact]
    [Trait("req", "REQ-FIX-04")]
    public void FourColumns()
    {
        Assert.Equal(4, BlockFit.Columns);
    }
}
