// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core.StaffTable;

using Xunit;

namespace T7UI.Core.Tests.StaffTable;

public sealed class RowTallyTests
{
    [Fact]
    [Trait("req", "REQ-STAFF-06")]
    public void FirstCallOnlyStartsTheClock()
    {
        RowTally tally = new(10_000);
        tally.Bind();

        Assert.Null(tally.TakeReport(1_000, 0));
    }

    [Fact]
    [Trait("req", "REQ-STAFF-06")]
    public void NoLineBeforeTheIntervalHasPassed()
    {
        RowTally tally = new(10_000);
        _ = tally.TakeReport(1_000, 0);
        tally.Bind();

        Assert.Null(tally.TakeReport(10_999, 0));
    }

    [Fact]
    [Trait("req", "REQ-STAFF-06")]
    public void LineAfterTheIntervalWhenCountsChanged()
    {
        RowTally tally = new(10_000);
        _ = tally.TakeReport(1_000, 0);
        tally.Bind();
        tally.Bind();
        tally.Rebind();
        tally.Unbind();
        tally.CellSet();
        tally.CellSkipped();

        string? line = tally.TakeReport(11_000, 4);

        Assert.Equal("T7UI staff-table rows: bind 2 rebind 1 unbind 1; cells: 1 numbers, 4 waiting, 1 skipped", line);
    }

    [Fact]
    [Trait("req", "REQ-STAFF-06")]
    public void NoLineWhenNothingChanged()
    {
        RowTally tally = new(10_000);
        _ = tally.TakeReport(1_000, 0);
        tally.Bind();
        Assert.NotNull(tally.TakeReport(11_000, 0));

        Assert.Null(tally.TakeReport(21_000, 0));
    }

    [Fact]
    [Trait("req", "REQ-STAFF-06")]
    public void ChangeInWaitingCellsAloneGivesALine()
    {
        RowTally tally = new(10_000);
        _ = tally.TakeReport(1_000, 0);

        Assert.NotNull(tally.TakeReport(11_000, 3));
    }

    [Fact]
    [Trait("req", "REQ-STAFF-06")]
    public void IntervalMustBePositive()
    {
        _ = Assert.Throws<ArgumentOutOfRangeException>(() => new RowTally(0));
    }
}
