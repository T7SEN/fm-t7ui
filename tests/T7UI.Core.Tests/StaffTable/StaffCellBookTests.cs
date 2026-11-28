// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core.StaffTable;

using Xunit;

namespace T7UI.Core.Tests.StaffTable;

public sealed class StaffCellBookTests
{
    private static readonly IntPtr TableA = new(0x1000);
    private static readonly IntPtr TableB = new(0x2000);

    [Fact]
    [Trait("req", "REQ-PERF-01")]
    public void AnUnknownPointerIsNotACell()
    {
        StaffCellBook book = new(16, 16);

        Assert.False(book.TryGet(new IntPtr(42), out _));
        Assert.Equal(0, book.Count);
    }

    [Fact]
    [Trait("req", "REQ-STAFF-01")]
    public void ALooseCellIsFoundWithItsFeatureAndShape()
    {
        StaffCellBook book = new(16, 16);
        book.AddLoose(new IntPtr(7), StaffFeature.Numbers, StaffCellShape.Profile);

        Assert.True(book.TryGet(new IntPtr(7), out StaffCellTag tag));
        Assert.Equal(StaffFeature.Numbers, tag.Feature);
        Assert.Equal(StaffCellShape.Profile, tag.Shape);
        Assert.True(tag.IsLoose);
        Assert.Equal(1, book.LooseCount);
    }

    [Fact]
    [Trait("req", "REQ-PERF-01")]
    public void TheLooseLimitClearsLooseCellsButKeepsTableCells()
    {
        StaffCellBook book = new(3, 16);
        Assert.True(book.AddTableCell(TableA, new IntPtr(100), StaffFeature.Search, StaffCellShape.Table));
        book.AddLoose(new IntPtr(1), StaffFeature.Numbers, StaffCellShape.Profile);
        book.AddLoose(new IntPtr(2), StaffFeature.Numbers, StaffCellShape.Profile);
        book.AddLoose(new IntPtr(3), StaffFeature.Numbers, StaffCellShape.Scout);

        book.AddLoose(new IntPtr(4), StaffFeature.Numbers, StaffCellShape.Profile);

        Assert.False(book.TryGet(new IntPtr(1), out _));
        Assert.False(book.TryGet(new IntPtr(3), out _));
        Assert.True(book.TryGet(new IntPtr(4), out _));
        Assert.True(book.TryGet(new IntPtr(100), out _));
        Assert.Equal(1, book.LooseCount);
        Assert.Equal(2, book.Count);
    }

    [Fact]
    [Trait("req", "REQ-COL-02")]
    public void AddLooseReportsOnlyTheAddThatForgotEveryLooseCell()
    {
        StaffCellBook book = new(2, 16);

        Assert.False(book.AddLoose(new IntPtr(1), StaffFeature.Numbers, StaffCellShape.Profile));
        Assert.False(book.AddLoose(new IntPtr(2), StaffFeature.Numbers, StaffCellShape.Profile));
        Assert.True(book.AddLoose(new IntPtr(3), StaffFeature.Numbers, StaffCellShape.Profile));
        Assert.False(book.AddLoose(new IntPtr(4), StaffFeature.Numbers, StaffCellShape.Profile));

        Assert.False(book.TryGet(new IntPtr(1), out _));
        Assert.True(book.TryGet(new IntPtr(3), out _));
        Assert.Equal(2, book.LooseCount);
    }

    [Fact]
    [Trait("req", "REQ-COL-02")]
    public void UpdatingAKnownLooseCellAtTheLimitForgetsNothing()
    {
        StaffCellBook book = new(2, 16);
        _ = book.AddLoose(new IntPtr(1), StaffFeature.Numbers, StaffCellShape.Profile);
        _ = book.AddLoose(new IntPtr(2), StaffFeature.Numbers, StaffCellShape.Profile);

        Assert.False(book.AddLoose(new IntPtr(2), StaffFeature.Numbers, StaffCellShape.Scout));

        Assert.True(book.TryGet(new IntPtr(1), out _));
        Assert.Equal(2, book.LooseCount);
    }

    [Fact]
    [Trait("req", "REQ-COL-02")]
    public void ALooseAddAtTheLimitReportsTheForgetEvenWhenItReplacesATableCell()
    {
        StaffCellBook book = new(1, 16);
        _ = book.AddLoose(new IntPtr(1), StaffFeature.Numbers, StaffCellShape.Profile);
        Assert.True(book.AddTableCell(TableA, new IntPtr(50), StaffFeature.Numbers, StaffCellShape.Table));

        Assert.True(book.AddLoose(new IntPtr(50), StaffFeature.Numbers, StaffCellShape.Profile));

        Assert.False(book.TryGet(new IntPtr(1), out _));
        Assert.Equal(0, book.CellsOf(TableA));
        Assert.Equal(1, book.LooseCount);
    }

    [Fact]
    [Trait("req", "REQ-STAFF-01")]
    public void AddingTheSameLooseCellTwiceCountsOnce()
    {
        StaffCellBook book = new(16, 16);
        book.AddLoose(new IntPtr(5), StaffFeature.Numbers, StaffCellShape.Profile);
        book.AddLoose(new IntPtr(5), StaffFeature.Numbers, StaffCellShape.Profile);

        Assert.Equal(1, book.LooseCount);
        Assert.True(book.RemoveLoose(new IntPtr(5)));
        Assert.False(book.RemoveLoose(new IntPtr(5)));
        Assert.Equal(0, book.LooseCount);
    }

    [Fact]
    [Trait("req", "REQ-STAFF-06")]
    public void DroppingATableForgetsOnlyItsCells()
    {
        StaffCellBook book = new(16, 16);
        _ = book.AddTableCell(TableA, new IntPtr(11), StaffFeature.Search, StaffCellShape.Table);
        _ = book.AddTableCell(TableA, new IntPtr(12), StaffFeature.Search, StaffCellShape.Table);
        _ = book.AddTableCell(TableB, new IntPtr(21), StaffFeature.Numbers, StaffCellShape.DataTable);

        Assert.Equal(2, book.DropTable(TableA));

        Assert.False(book.TryGet(new IntPtr(11), out _));
        Assert.True(book.TryGet(new IntPtr(21), out StaffCellTag tag));
        Assert.Equal(TableB, tag.Table);
        Assert.False(book.HasTable(TableA));
        Assert.True(book.HasTable(TableB));
        Assert.Equal(0, book.DropTable(TableA));
    }

    [Fact]
    [Trait("req", "REQ-PERF-01")]
    public void ATableAtItsLimitRefusesMoreCells()
    {
        StaffCellBook book = new(16, 2);
        Assert.True(book.AddTableCell(TableA, new IntPtr(1), StaffFeature.Search, StaffCellShape.Table));
        Assert.True(book.AddTableCell(TableA, new IntPtr(2), StaffFeature.Search, StaffCellShape.Table));

        Assert.False(book.AddTableCell(TableA, new IntPtr(3), StaffFeature.Search, StaffCellShape.Table));
        Assert.False(book.TryGet(new IntPtr(3), out _));
        Assert.True(book.AddTableCell(TableB, new IntPtr(3), StaffFeature.Search, StaffCellShape.Table));
    }

    [Fact]
    [Trait("req", "REQ-STAFF-06")]
    public void ACellAlreadyInItsTableIsNotCountedTwice()
    {
        StaffCellBook book = new(16, 2);
        Assert.True(book.AddTableCell(TableA, new IntPtr(1), StaffFeature.Search, StaffCellShape.Table));
        Assert.True(book.AddTableCell(TableA, new IntPtr(1), StaffFeature.Search, StaffCellShape.Table));

        Assert.Equal(1, book.CellsOf(TableA));
        Assert.True(book.AddTableCell(TableA, new IntPtr(2), StaffFeature.Search, StaffCellShape.Table));
    }

    [Fact]
    [Trait("req", "REQ-STAFF-06")]
    public void ARemovedCellIsGoneFromItsTable()
    {
        StaffCellBook book = new(16, 16);
        _ = book.AddTableCell(TableA, new IntPtr(1), StaffFeature.Numbers, StaffCellShape.Table);

        Assert.True(book.Remove(new IntPtr(1)));

        Assert.False(book.TryGet(new IntPtr(1), out _));
        Assert.Equal(0, book.CellsOf(TableA));
        Assert.False(book.Remove(new IntPtr(1)));
    }

    [Fact]
    [Trait("req", "REQ-SET-02")]
    public void RemovingAFeaturesLooseCellsKeepsTheOtherFeature()
    {
        StaffCellBook book = new(16, 16);
        book.AddLoose(new IntPtr(1), StaffFeature.Numbers, StaffCellShape.Profile);
        book.AddLoose(new IntPtr(2), StaffFeature.Search, StaffCellShape.Profile);
        _ = book.AddTableCell(TableA, new IntPtr(3), StaffFeature.Numbers, StaffCellShape.Table);

        Assert.Equal(1, book.RemoveLooseOf(StaffFeature.Numbers));

        Assert.False(book.TryGet(new IntPtr(1), out _));
        Assert.True(book.TryGet(new IntPtr(2), out _));
        Assert.True(book.TryGet(new IntPtr(3), out _));
        Assert.Equal(1, book.LooseCount);
    }

    [Fact]
    [Trait("req", "REQ-STAFF-06")]
    public void ALooseCellThatJoinsATableIsNoLongerLoose()
    {
        StaffCellBook book = new(16, 16);
        book.AddLoose(new IntPtr(9), StaffFeature.Numbers, StaffCellShape.Profile);
        _ = book.AddTableCell(TableA, new IntPtr(9), StaffFeature.Numbers, StaffCellShape.Table);

        Assert.Equal(0, book.LooseCount);
        Assert.True(book.TryGet(new IntPtr(9), out StaffCellTag tag));
        Assert.False(tag.IsLoose);
        Assert.Equal(1, book.DropTable(TableA));
        Assert.Equal(0, book.Count);
    }

    [Fact]
    [Trait("req", "REQ-STAFF-06")]
    public void ACellMovedToAnotherTableLeavesTheFirst()
    {
        StaffCellBook book = new(16, 16);
        _ = book.AddTableCell(TableA, new IntPtr(9), StaffFeature.Numbers, StaffCellShape.Table);
        _ = book.AddTableCell(TableB, new IntPtr(9), StaffFeature.Search, StaffCellShape.Table);

        Assert.Equal(0, book.CellsOf(TableA));
        Assert.Equal(0, book.DropTable(TableA));
        Assert.True(book.TryGet(new IntPtr(9), out StaffCellTag tag));
        Assert.Equal(StaffFeature.Search, tag.Feature);
    }

    [Fact]
    [Trait("req", "REQ-CORE-08")]
    public void ClearForgetsEverything()
    {
        StaffCellBook book = new(16, 16);
        book.AddLoose(new IntPtr(1), StaffFeature.Numbers, StaffCellShape.Profile);
        _ = book.AddTableCell(TableA, new IntPtr(2), StaffFeature.Search, StaffCellShape.Table);

        book.Clear();

        Assert.Equal(0, book.Count);
        Assert.Equal(0, book.LooseCount);
        Assert.False(book.HasTable(TableA));
    }

    [Fact]
    [Trait("req", "REQ-PERF-01")]
    public void LimitsMustBePositive()
    {
        _ = Assert.Throws<ArgumentOutOfRangeException>(() => new StaffCellBook(0, 1));
        _ = Assert.Throws<ArgumentOutOfRangeException>(() => new StaffCellBook(1, 0));
    }
}
