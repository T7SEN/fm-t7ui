// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core.TeamFixtures;

using Xunit;

namespace T7UI.Core.Tests.TeamFixtures;

public sealed class TileRoomTests
{
    private const double BarHeight = 63;
    private const double RowHeight = 20;

    private static readonly double[] SmallRow = { 10, 10, 10, 10 };

    // Two rows whose widest columns add up to 222, so 262 with a padding of 16 and gaps of 8.
    private static readonly double[] MockupRows = { 32, 80, 70, 40, 32, 78, 66, 40 };

    [Fact]
    [Trait("req", "REQ-FIX-04")]
    public void FreeSpaceLessTheGapAndTheSlack()
    {
        // The bar starts at 800, the badge's container at 1100: 300 free, less 8 and 16.
        Assert.Equal(276, TileRoom.For(800, 1100, 0, 1));
    }

    [Fact]
    [Trait("req", "REQ-FIX-04")]
    public void TheRowsOwnWidthCountsAsRoom()
    {
        // The same bar with the row already 120 wide: the container starts 120 further left.
        Assert.Equal(TileRoom.For(800, 1100, 0, 1), TileRoom.For(800, 980, 120, 1));
    }

    [Fact]
    [Trait("req", "REQ-FIX-04")]
    public void NoFreeSpaceGivesNoRoom()
    {
        double room = TileRoom.For(800, 800, 0, 1);
        Assert.True(room <= 0);
        Assert.Equal(0, BlockFit.Count(room, BarHeight, SmallRow, RowHeight, 0, 0, 0));
    }

    [Theory]
    [Trait("req", "REQ-FIX-04")]
    [InlineData(double.NaN, 1100, 0)]
    [InlineData(800, double.NaN, 0)]
    [InlineData(800, 1100, double.NaN)]
    [InlineData(double.PositiveInfinity, 1100, 0)]
    [InlineData(800, double.NegativeInfinity, 0)]
    [InlineData(800, 1100, double.PositiveInfinity)]
    [InlineData(800, 1100, -1)]
    public void AMeasureThatIsNotRealGivesNaN(double barStart, double containerStart, double rowWidth)
    {
        double room = TileRoom.For(barStart, containerStart, rowWidth, 1);
        Assert.True(double.IsNaN(room));
        Assert.Equal(0, BlockFit.Count(room, BarHeight, SmallRow, RowHeight, 0, 0, 0));
    }

    [Fact]
    [Trait("req", "REQ-FIX-04")]
    public void APositionLeftOfTheScreenIsStillAMeasure()
    {
        // A window shrunk until the bar's right part starts left of the screen: still a real
        // room, so tiles can drop.
        Assert.Equal(276, TileRoom.For(-100, 200, 0, 1));
        Assert.Equal(-74, TileRoom.For(-50, -100, 0, 1));
        Assert.Equal(0, BlockFit.Count(TileRoom.For(-50, -100, 0, 1), BarHeight, SmallRow, RowHeight, 0, 0, 0));
    }

    [Fact]
    [Trait("req", "REQ-FIX-04")]
    public void AShareOfAHalfCountsTheWholeFreeSpace()
    {
        // The menu's side holds as much free space as the right part: 100 there, 100 here.
        Assert.Equal(176, TileRoom.For(800, 900, 0, 0.5));
    }

    [Fact]
    [Trait("req", "REQ-FIX-04")]
    public void TheRoomStaysPutAsTilesShowWhenTheSpaceIsShared()
    {
        // 326 free with no tile, half on each side. A tile of 116 with its margin of 8 takes 62
        // from each side: the right part starts 62 further left and the group 124 further left.
        Assert.Equal(302, TileRoom.For(838, 1001, 0, 0.5));
        Assert.Equal(302, TileRoom.For(776, 877, 124, 0.5));
    }

    [Fact]
    [Trait("req", "REQ-FIX-04")]
    public void TheBarOfTheFirstRoundHasRoomForTwoRows()
    {
        // The first in-game round at 1920x1080: one tile shown, the right part at 777, the group
        // at 878, the row 123 with its margin. The whole free space gives 301; the right part's
        // share alone gave 200. A box of two rows 262 wide, about the size of the approved
        // mockup, fits in the first and not in the second.
        double whole = TileRoom.For(777, 878, 123, 0.5);
        double shareOnly = TileRoom.For(777, 878, 123, 1);
        Assert.Equal(301, whole);
        Assert.Equal(200, shareOnly);
        Assert.Equal(2, BlockFit.Count(whole, BarHeight, MockupRows, RowHeight, 8, 16, 8));
        Assert.Equal(0, BlockFit.Count(shareOnly, BarHeight, MockupRows, RowHeight, 8, 16, 8));
    }

    [Theory]
    [Trait("req", "REQ-FIX-04")]
    [InlineData(0)]
    [InlineData(-0.5)]
    [InlineData(1.5)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public void AShareThatIsNotRealGivesNaN(double share)
    {
        double room = TileRoom.For(800, 1100, 0, share);
        Assert.True(double.IsNaN(room));
        Assert.Equal(0, BlockFit.Count(room, BarHeight, SmallRow, RowHeight, 0, 0, 0));
    }

    [Theory]
    [Trait("req", "REQ-FIX-04")]
    [InlineData(1, 2, 0.5)]
    [InlineData(1, 1, 1)]
    [InlineData(2, 3, 2d / 3)]
    public void TheShareIsThePartsGrowOverTheWholeRow(double part, double total, double share)
    {
        Assert.Equal(share, TileRoom.Share(part, total));
    }

    [Theory]
    [Trait("req", "REQ-FIX-04")]
    [InlineData(0, 2)]
    [InlineData(-1, 2)]
    [InlineData(1, 0)]
    [InlineData(2, 1)]
    [InlineData(double.NaN, 2)]
    [InlineData(1, double.NaN)]
    [InlineData(double.PositiveInfinity, double.PositiveInfinity)]
    public void APartThatDoesNotGrowHasNoShare(double part, double total)
    {
        Assert.True(double.IsNaN(TileRoom.Share(part, total)));
    }

    [Fact]
    [Trait("req", "REQ-FIX-04")]
    public void GapAndSlack()
    {
        Assert.Equal(8, TileRoom.Gap);
        Assert.Equal(16, TileRoom.Slack);
    }
}
