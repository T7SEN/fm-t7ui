// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core.TeamFixtures;

using Xunit;

namespace T7UI.Core.Tests.TeamFixtures;

public sealed class TileRoomTests
{
    private const double BarHeight = 63;
    private const double RowHeight = 20;

    private static readonly BlockRow[] SmallRow = { new(false, 10, 10, 10, 10) };

    // Two rows whose widest columns add up to 222, so 262 with a padding of 16 and gaps of 8.
    private static readonly BlockRow[] MockupRows = { new(false, 32, 80, 70, 40), new(false, 32, 78, 66, 40) };

    [Fact]
    [Trait("req", "REQ-FIX-04")]
    public void FreeSpaceLessTheGapAndTheSlack()
    {
        // The bar's right part is 700 wide, the group with the badge 400: 300 free, less 8 and 16.
        Assert.Equal(276, TileRoom.For(700, 400, 0, 1));
    }

    [Fact]
    [Trait("req", "REQ-FIX-04")]
    public void TheRowsOwnWidthCountsAsRoom()
    {
        // The same bar with the box already 120 wide: the group is 120 wider.
        Assert.Equal(TileRoom.For(700, 400, 0, 1), TileRoom.For(700, 520, 120, 1));
    }

    [Fact]
    [Trait("req", "REQ-FIX-04")]
    public void NoFreeSpaceGivesNoRoom()
    {
        double room = TileRoom.For(700, 700, 0, 1);
        Assert.True(room <= 0);
        Assert.Equal(0, BlockFit.Plan(room, BarHeight, SmallRow, RowHeight, 0, 0, 0).Rows);
    }

    [Theory]
    [Trait("req", "REQ-FIX-04")]
    [InlineData(double.NaN, 400, 0)]
    [InlineData(700, double.NaN, 0)]
    [InlineData(700, 400, double.NaN)]
    [InlineData(double.PositiveInfinity, 400, 0)]
    [InlineData(700, double.PositiveInfinity, 0)]
    [InlineData(700, 400, double.PositiveInfinity)]
    [InlineData(-1, 400, 0)]
    [InlineData(700, -1, 0)]
    [InlineData(700, 400, -1)]
    public void AMeasureThatIsNotRealGivesNaN(double partWidth, double groupWidth, double boxWidth)
    {
        double room = TileRoom.For(partWidth, groupWidth, boxWidth, 1);
        Assert.True(double.IsNaN(room));
        Assert.Equal(0, BlockFit.Plan(room, BarHeight, SmallRow, RowHeight, 0, 0, 0).Rows);
    }

    [Fact]
    [Trait("req", "REQ-FIX-04")]
    public void AGroupWiderThanTheBarsPartIsStillAMeasure()
    {
        // A bar squeezed until the group sticks out of the right part: still a real room, so
        // rows can drop.
        double room = TileRoom.For(400, 450, 0, 1);
        Assert.Equal(-74, room);
        Assert.Equal(0, BlockFit.Plan(room, BarHeight, SmallRow, RowHeight, 0, 0, 0).Rows);
    }

    [Fact]
    [Trait("req", "REQ-FIX-04")]
    public void AShareOfAHalfCountsTheWholeFreeSpace()
    {
        // The menu's side holds as much free space as the right part: 100 there, 100 here.
        Assert.Equal(176, TileRoom.For(500, 400, 0, 0.5));
    }

    [Fact]
    [Trait("req", "REQ-FIX-04")]
    public void TheRoomStaysPutAsTilesShowWhenTheSpaceIsShared()
    {
        // 326 free with no tile, half on each side. A tile of 116 with its margin of 8 takes 62
        // from each side: the right part is 62 wider and the group 124 wider.
        Assert.Equal(302, TileRoom.For(1082, 919, 0, 0.5));
        Assert.Equal(302, TileRoom.For(1144, 1043, 124, 0.5));
    }

    [Fact]
    [Trait("req", "REQ-FIX-04")]
    public void TheBarOfTheFirstRoundHasRoomForTwoRows()
    {
        // The first in-game round at 1920x1080: one tile shown, the group 101 narrower than
        // the right part, the row 123 with its margin. The whole free space gives 301; the right part's
        // share alone gave 200. A box of two rows 262 wide, about the size of the approved
        // mockup, fits in the first; the second has no room for its date.
        double whole = TileRoom.For(1143, 1042, 123, 0.5);
        double shareOnly = TileRoom.For(1143, 1042, 123, 1);
        Assert.Equal(301, whole);
        Assert.Equal(200, shareOnly);
        Assert.Equal(new BlockPlan(BlockForm.Full, 2, 0, 0), BlockFit.Plan(whole, BarHeight, MockupRows, RowHeight, 8, 16, 8));
        Assert.Equal(new BlockPlan(BlockForm.NoDate, 2, 0, 0), BlockFit.Plan(shareOnly, BarHeight, MockupRows, RowHeight, 8, 16, 8));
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
        Assert.Equal(0, BlockFit.Plan(room, BarHeight, SmallRow, RowHeight, 0, 0, 0).Rows);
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
