// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core.TeamFixtures;

using Xunit;

namespace T7UI.Core.Tests.TeamFixtures;

public sealed class BlockFitTests
{
    // The 27.2.1 bar at 1920×1080: 48 high, a text 17 high, 3 of padding (docs/results, 2026-12-22).
    private const double RoomHeight = 48;
    private const double RowHeight = 17;
    private const double PadY = 3;
    private const double Gap = 8;
    private const double PadX = 8;

    // Full: 8 + 22 + 8 + 100 + 8 + 76 + 8 + 52 = 282. Without the date 198, team and opponent 138.
    private static readonly BlockRow Match = new(false, 22, 100, 76, 52);
    private static readonly BlockRow Narrower = new(false, 22, 90, 70, 60);

    // 130 for the text that says there is no match; it may run on over the date and days columns.
    private static readonly BlockRow NoMatch = new(true, 22, 130, 0, 0);

    [Fact]
    [Trait("req", "REQ-FIX-04")]
    public void RoomForEverythingShowsTheFullBox()
    {
        Assert.Equal(new BlockPlan(BlockForm.Full, 1, 0, 0), Plan(282, Match));
        Assert.Equal(new BlockPlan(BlockForm.Full, 2, 0, 0), Plan(326, Match, Match));
    }

    [Fact]
    [Trait("req", "REQ-FIX-04")]
    public void AColumnTakesItsWidestRow()
    {
        // 8 + 22 + 8 + 100 + 8 + 76 + 8 + 60 = 290.
        Assert.Equal(BlockForm.Full, Plan(290, Match, Narrower).Form);
        Assert.Equal(BlockForm.NoDate, Plan(289, Match, Narrower).Form);
    }

    [Fact]
    [Trait("req", "REQ-FIX-04")]
    public void ATightBarDropsTheDateThenTheDays()
    {
        Assert.Equal(new BlockPlan(BlockForm.NoDate, 2, 0, 0), Plan(281, Match, Match));
        Assert.Equal(new BlockPlan(BlockForm.NoDate, 2, 0, 0), Plan(198, Match, Match));
        Assert.Equal(new BlockPlan(BlockForm.TeamAndOpponent, 2, 0, 0), Plan(197, Match, Match));
        Assert.Equal(new BlockPlan(BlockForm.TeamAndOpponent, 2, 0, 0), Plan(138, Match, Match));
    }

    [Fact]
    [Trait("req", "REQ-FIX-04")]
    public void OnlyThenDoRowsDropFromTheLast()
    {
        BlockRow wide = new(false, 22, 160, 76, 52);

        Assert.Equal(new BlockPlan(BlockForm.TeamAndOpponent, 1, 0, 0), Plan(140, Match, wide));
        Assert.Equal(0, Plan(137, Match, wide).Rows);
    }

    [Fact]
    [Trait("req", "REQ-FIX-04")]
    public void TheRowsLeftTakeTheirWidestFormAgain()
    {
        BlockRow tooWide = new(false, 22, 300, 76, 52);

        Assert.Equal(new BlockPlan(BlockForm.Full, 1, 0, 0), Plan(282, Match, tooWide));
    }

    [Fact]
    [Trait("req", "REQ-FIX-03")]
    public void TheNoMatchTextRunsOverTheDateAndDays()
    {
        // The date and days columns with their gaps are 144 wide, more than the text needs.
        Assert.Equal(new BlockPlan(BlockForm.Full, 2, 0, 0), Plan(282, Match, NoMatch));

        // Without the date they are 60 wide, so the text needs 70 of the opponent column's 100.
        Assert.Equal(new BlockPlan(BlockForm.NoDate, 2, 0, 70), Plan(198, Match, NoMatch));

        // With neither, the column is as wide as the text: 8 + 22 + 8 + 130 = 168.
        Assert.Equal(new BlockPlan(BlockForm.TeamAndOpponent, 2, 0, 130), Plan(168, Match, NoMatch));
        Assert.Equal(1, Plan(167, Match, NoMatch).Rows);
    }

    [Fact]
    [Trait("req", "REQ-FIX-03")]
    public void WithNoMatchAtAllTheDateAndDaysTakeNoRoom()
    {
        Assert.Equal(new BlockPlan(BlockForm.Full, 2, 0, 130), Plan(168, NoMatch, NoMatch));
        Assert.Equal(0, Plan(167, NoMatch, NoMatch).Rows);
    }

    [Theory]
    [Trait("req", "REQ-FIX-04")]
    [InlineData(17)]
    [InlineData(18)]
    public void ThreeRowsFitTheGamesBarAtBothHeightsItRoundsTo(double rowHeight)
    {
        // The game rounds a text's height by where it lies, so the same row reads 17 or 18 high.
        BlockRow[] rows = { Match, Match, Match };

        Assert.Equal(3, BlockFit.Plan(326, 48, rows, rowHeight, 4, 9, 3).Rows);
    }

    [Fact]
    [Trait("req", "REQ-FIX-01")]
    public void ThreeRowsMoveCloserTogetherToFit()
    {
        // 3 + 51 = 54 in 48: each of the two later rows moves up by 3.
        Assert.Equal(new BlockPlan(BlockForm.Full, 3, 3, 0), Plan(326, Match, Match, Match));
    }

    [Fact]
    [Trait("req", "REQ-FIX-04")]
    public void RowsNeverOverlapSoFarThatLettersTouch()
    {
        // 3 rows in 44 would need 5 of 17; the most is 4.76.
        Assert.Equal(new BlockPlan(BlockForm.Full, 2, 0, 0), BlockFit.Plan(326, 44, new[] { Match, Match, Match }, RowHeight, Gap, PadX, PadY));
    }

    [Fact]
    [Trait("req", "REQ-FIX-04")]
    public void ARowLessGivesTheRowsTheirSpaceBack()
    {
        BlockRow wide = new(false, 22, 160, 76, 52);

        Assert.Equal(new BlockPlan(BlockForm.TeamAndOpponent, 2, 0, 0), Plan(140, Match, Match, wide));
    }

    [Fact]
    [Trait("req", "REQ-FIX-04")]
    public void AWidthThatIsNotRealStopsTheRows()
    {
        Assert.Equal(1, Plan(326, Match, Match with { Opponent = double.NaN }, Match).Rows);
        Assert.Equal(0, Plan(326, Match with { Team = 0 }).Rows);
        Assert.Equal(0, Plan(326, Match with { Date = -1 }).Rows);
        Assert.Equal(0, Plan(326, Match with { Days = double.PositiveInfinity }).Rows);
        Assert.Equal(0, Plan(326, NoMatch with { Opponent = 0 }).Rows);
    }

    [Theory]
    [Trait("req", "REQ-FIX-04")]
    [InlineData(0, 48, 17)]
    [InlineData(double.NaN, 48, 17)]
    [InlineData(-5, 48, 17)]
    [InlineData(326, 0, 17)]
    [InlineData(326, double.NaN, 17)]
    [InlineData(326, 48, double.NaN)]
    [InlineData(326, 48, 0)]
    [InlineData(326, 19, 17)]
    public void NoRoomOrNoRowHeightFitsNothing(double roomWidth, double roomHeight, double rowHeight)
    {
        Assert.Equal(0, BlockFit.Plan(roomWidth, roomHeight, new[] { Match }, rowHeight, Gap, PadX, PadY).Rows);
    }

    [Fact]
    [Trait("req", "REQ-FIX-04")]
    public void AGapOrPaddingBelowZeroOrNaNCountsAsNone()
    {
        Assert.Equal(1, BlockFit.Plan(250, 17, new[] { Match }, RowHeight, -5, double.NaN, -1).Rows);
        Assert.Equal(BlockForm.Full, BlockFit.Plan(250, 17, new[] { Match }, RowHeight, -5, double.NaN, -1).Form);
    }

    [Fact]
    [Trait("req", "REQ-FIX-04")]
    public void NoRowsFitNothing()
    {
        Assert.Equal(0, Plan(326).Rows);
        _ = Assert.Throws<ArgumentNullException>(() => BlockFit.Plan(326, 48, null!, 17, 8, 8, 3));
    }

    [Fact]
    [Trait("req", "REQ-PERF-01")]
    public void PlanAllocatesNothing()
    {
        List<BlockRow> rows = new() { Match, NoMatch, Match };
        _ = BlockFit.Plan(170, RoomHeight, rows, RowHeight, Gap, PadX, PadY);

        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 100; i++)
        {
            _ = BlockFit.Plan(170, RoomHeight, rows, RowHeight, Gap, PadX, PadY);
        }

        Assert.Equal(before, GC.GetAllocatedBytesForCurrentThread());
    }

    [Fact]
    [Trait("req", "REQ-FIX-04")]
    public void TheRowHeightIsTheTallestRealHeight()
    {
        Assert.Equal(21, BlockFit.RowHeight(new[] { 18, double.NaN, 21, -1, double.PositiveInfinity }));
        Assert.True(double.IsNaN(BlockFit.RowHeight(Array.Empty<double>())));
        Assert.True(double.IsNaN(BlockFit.RowHeight(new[] { double.NaN, 0, -3 })));
        _ = Assert.Throws<ArgumentNullException>(() => BlockFit.RowHeight(null!));
    }

    [Theory]
    [Trait("req", "REQ-FIX-04")]
    [InlineData(BlockForm.Full, true, true)]
    [InlineData(BlockForm.NoDate, false, true)]
    [InlineData(BlockForm.TeamAndOpponent, false, false)]
    public void EachFormHasItsColumns(BlockForm form, bool date, bool days)
    {
        Assert.True(BlockFit.HasColumn(form, 0));
        Assert.True(BlockFit.HasColumn(form, 1));
        Assert.Equal(date, BlockFit.HasColumn(form, BlockFit.DateColumn));
        Assert.Equal(days, BlockFit.HasColumn(form, BlockFit.DaysColumn));
        Assert.Equal(4, BlockFit.Columns);
    }

    private static BlockPlan Plan(double room, params BlockRow[] rows)
    {
        return BlockFit.Plan(room, RoomHeight, rows, RowHeight, Gap, PadX, PadY);
    }

    [Fact]
    [Trait("req", "REQ-FIX-04")]
    public void UntilMeasuredTheLastPlanStaysWhileTheShownRowsKeepTheirKind()
    {
        BlockPlan last = new(BlockForm.Full, 2, 3, 40);
        bool[] then = { false, true, false };
        bool[] now = { false, true, true };
        bool[] show = { true, true, false };

        Assert.Equal(last, BlockFit.UntilMeasured(last, then, now, show));
    }

    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [Trait("req", "REQ-FIX-04")]
    public void AShownRowThatChangesKindDropsToTheNarrowestFormUntilMeasured(bool then, bool now)
    {
        BlockPlan last = new(BlockForm.Full, 1, 0, 40);

        bool[] show = { true };

        Assert.Equal(
            new BlockPlan(BlockForm.TeamAndOpponent, 1, 0, 0),
            BlockFit.UntilMeasured(last, new[] { then }, new[] { now }, show));
    }
}
