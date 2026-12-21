// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core.TeamFixtures;

using Xunit;

namespace T7UI.Core.Tests.TeamFixtures;

public sealed class TileRoomTests
{
    [Fact]
    [Trait("req", "REQ-FIX-04")]
    public void FreeSpaceLessTheGapAndTheSlack()
    {
        // The bar starts at 800, the badge's container at 1100: 300 free, less 8 and 16.
        Assert.Equal(276, TileRoom.For(800, 1100, 0));
    }

    [Fact]
    [Trait("req", "REQ-FIX-04")]
    public void TheRowsOwnWidthCountsAsRoom()
    {
        // The same bar with the row already 120 wide: the container starts 120 further left.
        Assert.Equal(TileRoom.For(800, 1100, 0), TileRoom.For(800, 980, 120));
    }

    [Fact]
    [Trait("req", "REQ-FIX-04")]
    public void NoFreeSpaceGivesNoRoom()
    {
        double room = TileRoom.For(800, 800, 0);
        Assert.True(room <= 0);
        Assert.Equal(0, TileFit.Count(room, new double[] { 50 }, TileRoom.Gap));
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
        double room = TileRoom.For(barStart, containerStart, rowWidth);
        Assert.True(double.IsNaN(room));
        Assert.Equal(0, TileFit.Count(room, new double[] { 50 }, TileRoom.Gap));
    }

    [Fact]
    [Trait("req", "REQ-FIX-04")]
    public void APositionLeftOfTheScreenIsStillAMeasure()
    {
        // A window shrunk until the bar's right part starts left of the screen: still a real
        // room, so tiles can drop.
        Assert.Equal(276, TileRoom.For(-100, 200, 0));
        Assert.Equal(-74, TileRoom.For(-50, -100, 0));
        Assert.Equal(0, TileFit.Count(TileRoom.For(-50, -100, 0), new double[] { 50 }, TileRoom.Gap));
    }

    [Fact]
    [Trait("req", "REQ-FIX-04")]
    public void GapAndSlack()
    {
        Assert.Equal(8, TileRoom.Gap);
        Assert.Equal(16, TileRoom.Slack);
    }
}
