// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core.Squad;

using Xunit;

namespace T7UI.Core.Tests.Squad;

public sealed class SquadCellBookTests
{
    private static readonly IntPtr TableA = new(0x1000);
    private static readonly IntPtr TableB = new(0x2000);
    private static readonly IntPtr TableC = new(0x3000);

    [Fact]
    [Trait("req", "REQ-PERF-01")]
    public void AnEmptyBookKnowsNoText()
    {
        SquadCellBook book = new(4, 16);

        Assert.False(book.TryGet(new IntPtr(42), out _));
        Assert.False(book.TryGet(IntPtr.Zero, out _));
        Assert.Equal(0, book.Count);
        Assert.Equal(0, book.TableCount);
    }

    [Fact]
    [Trait("req", "REQ-SQUAD-01")]
    public void AnAddedTextIsFoundWithItsTag()
    {
        SquadCellBook book = new(4, 16);

        Assert.True(book.Add(TableA, new IntPtr(7), SquadCellKind.Fatigue, SquadFeature.Jadedness));

        Assert.True(book.TryGet(new IntPtr(7), out SquadCellTag tag));
        Assert.Equal(SquadCellKind.Fatigue, tag.Kind);
        Assert.Equal(SquadFeature.Jadedness, tag.Feature);
        Assert.Equal(TableA, tag.Table);
        Assert.Equal(1, book.Count);
        Assert.Equal(1, book.TableCount);
        Assert.Equal(1, book.CellsOf(TableA));
    }

    [Fact]
    [Trait("req", "REQ-PERF-01")]
    public void AZeroPointerIsRefused()
    {
        SquadCellBook book = new(4, 16);

        Assert.False(book.Add(TableA, IntPtr.Zero, SquadCellKind.Condition, SquadFeature.Condition));
        Assert.False(book.Add(IntPtr.Zero, new IntPtr(1), SquadCellKind.Condition, SquadFeature.Condition));

        Assert.Equal(0, book.Count);
        Assert.Equal(0, book.TableCount);
        Assert.False(book.TryGet(IntPtr.Zero, out _));
        Assert.False(book.TryGet(new IntPtr(1), out _));
    }

    [Fact]
    [Trait("req", "REQ-SQUAD-01")]
    public void KindNoneIsRefused()
    {
        SquadCellBook book = new(4, 16);

        Assert.False(book.Add(TableA, new IntPtr(1), SquadCellKind.None, SquadFeature.Condition));
        Assert.False(book.Add(TableA, new IntPtr(2), (SquadCellKind)99, SquadFeature.Condition));

        Assert.Equal(0, book.Count);
        Assert.Equal(0, book.TableCount);
    }

    [Fact]
    [Trait("req", "REQ-PERF-01")]
    public void ATableAtItsLimitRefusesMoreTexts()
    {
        SquadCellBook book = new(4, 2);
        Assert.True(book.Add(TableA, new IntPtr(1), SquadCellKind.Condition, SquadFeature.Condition));
        Assert.True(book.Add(TableA, new IntPtr(2), SquadCellKind.Sharpness, SquadFeature.Condition));

        Assert.False(book.Add(TableA, new IntPtr(3), SquadCellKind.Condition, SquadFeature.Condition));

        Assert.False(book.TryGet(new IntPtr(3), out _));
        Assert.Equal(2, book.CellsOf(TableA));
        Assert.True(book.Add(TableB, new IntPtr(3), SquadCellKind.Condition, SquadFeature.Condition));
    }

    [Fact]
    [Trait("req", "REQ-PERF-01")]
    public void TheBookAtItsTableLimitRefusesANewTable()
    {
        SquadCellBook book = new(2, 16);
        Assert.True(book.Add(TableA, new IntPtr(1), SquadCellKind.Condition, SquadFeature.Condition));
        Assert.True(book.Add(TableB, new IntPtr(2), SquadCellKind.Condition, SquadFeature.Condition));

        Assert.False(book.Add(TableC, new IntPtr(3), SquadCellKind.Condition, SquadFeature.Condition));

        Assert.False(book.TryGet(new IntPtr(3), out _));
        Assert.Equal(2, book.TableCount);
        Assert.Equal(0, book.CellsOf(TableC));

        // A table already in the book still takes texts.
        Assert.True(book.Add(TableA, new IntPtr(4), SquadCellKind.Sharpness, SquadFeature.Condition));

        // Dropping a table makes room.
        Assert.Equal(1, book.DropTable(TableB));
        Assert.True(book.Add(TableC, new IntPtr(3), SquadCellKind.Condition, SquadFeature.Condition));
    }

    [Fact]
    [Trait("req", "REQ-STAFF-06")]
    public void AddingTheSameTextAgainReplacesItsTag()
    {
        SquadCellBook book = new(4, 1);
        Assert.True(book.Add(TableA, new IntPtr(1), SquadCellKind.Condition, SquadFeature.Condition));

        // A full table still takes a text it already holds.
        Assert.True(book.Add(TableA, new IntPtr(1), SquadCellKind.Fatigue, SquadFeature.Jadedness));

        Assert.True(book.TryGet(new IntPtr(1), out SquadCellTag tag));
        Assert.Equal(SquadCellKind.Fatigue, tag.Kind);
        Assert.Equal(SquadFeature.Jadedness, tag.Feature);
        Assert.Equal(1, book.Count);
        Assert.Equal(1, book.CellsOf(TableA));
    }

    [Fact]
    [Trait("req", "REQ-STAFF-06")]
    public void AReusedPointerMovesToItsNewTable()
    {
        SquadCellBook book = new(4, 16);
        Assert.True(book.Add(TableA, new IntPtr(9), SquadCellKind.Condition, SquadFeature.Condition));
        Assert.True(book.Add(TableA, new IntPtr(10), SquadCellKind.Condition, SquadFeature.Condition));

        Assert.True(book.Add(TableB, new IntPtr(9), SquadCellKind.MoraleWord, SquadFeature.Condition));

        Assert.True(book.TryGet(new IntPtr(9), out SquadCellTag tag));
        Assert.Equal(TableB, tag.Table);
        Assert.Equal(SquadCellKind.MoraleWord, tag.Kind);
        Assert.Equal(1, book.CellsOf(TableA));
        Assert.Equal(1, book.CellsOf(TableB));
        Assert.Equal(2, book.Count);
        Assert.Equal(1, book.DropTable(TableA));
        Assert.True(book.TryGet(new IntPtr(9), out _));
    }

    [Fact]
    [Trait("req", "REQ-STAFF-06")]
    public void AReusedPointerThatEmptiesItsTableFreesTheTable()
    {
        SquadCellBook book = new(1, 16);
        Assert.True(book.Add(TableA, new IntPtr(9), SquadCellKind.Condition, SquadFeature.Condition));

        Assert.True(book.Add(TableB, new IntPtr(9), SquadCellKind.Condition, SquadFeature.Condition));

        Assert.Equal(1, book.TableCount);
        Assert.Equal(0, book.CellsOf(TableA));
        Assert.Equal(1, book.CellsOf(TableB));
    }

    [Fact]
    [Trait("req", "REQ-STAFF-06")]
    public void AReusedPointerRefusedByItsNewTableIsForgotten()
    {
        SquadCellBook book = new(4, 1);
        Assert.True(book.Add(TableA, new IntPtr(1), SquadCellKind.Condition, SquadFeature.Condition));
        Assert.True(book.Add(TableB, new IntPtr(2), SquadCellKind.Condition, SquadFeature.Condition));

        // The address now holds another text; its old tag must not stay behind.
        Assert.False(book.Add(TableB, new IntPtr(1), SquadCellKind.Sharpness, SquadFeature.Condition));

        Assert.False(book.TryGet(new IntPtr(1), out _));
        Assert.Equal(0, book.CellsOf(TableA));
        Assert.Equal(1, book.CellsOf(TableB));
        Assert.Equal(1, book.Count);
    }

    [Fact]
    [Trait("req", "REQ-STAFF-06")]
    public void RemovingATextForgetsIt()
    {
        SquadCellBook book = new(4, 16);
        Assert.True(book.Add(TableA, new IntPtr(1), SquadCellKind.Condition, SquadFeature.Condition));
        Assert.True(book.Add(TableA, new IntPtr(2), SquadCellKind.Condition, SquadFeature.Condition));

        Assert.True(book.Remove(new IntPtr(1)));

        Assert.False(book.TryGet(new IntPtr(1), out _));
        Assert.Equal(1, book.CellsOf(TableA));
        Assert.False(book.Remove(new IntPtr(1)));
        Assert.False(book.Remove(IntPtr.Zero));
    }

    [Fact]
    [Trait("req", "REQ-STAFF-06")]
    public void RemovingTheLastTextOfATableEmptiesTheTable()
    {
        SquadCellBook book = new(4, 16);
        Assert.True(book.Add(TableA, new IntPtr(1), SquadCellKind.Condition, SquadFeature.Condition));

        Assert.True(book.Remove(new IntPtr(1)));

        Assert.Equal(0, book.TableCount);
        Assert.Equal(0, book.Count);
    }

    [Fact]
    [Trait("req", "REQ-STAFF-06")]
    public void DroppingATableForgetsOnlyItsTexts()
    {
        SquadCellBook book = new(4, 16);
        Assert.True(book.Add(TableA, new IntPtr(11), SquadCellKind.Condition, SquadFeature.Condition));
        Assert.True(book.Add(TableA, new IntPtr(12), SquadCellKind.Fatigue, SquadFeature.Jadedness));
        Assert.True(book.Add(TableB, new IntPtr(21), SquadCellKind.Sharpness, SquadFeature.Condition));

        Assert.Equal(2, book.DropTable(TableA));

        Assert.False(book.TryGet(new IntPtr(11), out _));
        Assert.False(book.TryGet(new IntPtr(12), out _));
        Assert.True(book.TryGet(new IntPtr(21), out SquadCellTag tag));
        Assert.Equal(TableB, tag.Table);
        Assert.Equal(1, book.Count);
        Assert.Equal(1, book.TableCount);
        Assert.Equal(0, book.DropTable(TableA));
        Assert.Equal(0, book.DropTable(IntPtr.Zero));
    }

    [Fact]
    [Trait("req", "REQ-SET-02")]
    public void RemovingAFeatureKeepsTheOtherFeature()
    {
        SquadCellBook book = new(4, 16);
        Assert.True(book.Add(TableA, new IntPtr(1), SquadCellKind.Condition, SquadFeature.Condition));
        Assert.True(book.Add(TableA, new IntPtr(2), SquadCellKind.Fatigue, SquadFeature.Jadedness));
        Assert.True(book.Add(TableB, new IntPtr(3), SquadCellKind.MoraleWord, SquadFeature.Condition));
        Assert.True(book.Add(TableC, new IntPtr(4), SquadCellKind.Fatigue, SquadFeature.Jadedness));

        Assert.Equal(2, book.RemoveFeature(SquadFeature.Jadedness));

        Assert.False(book.TryGet(new IntPtr(2), out _));
        Assert.False(book.TryGet(new IntPtr(4), out _));
        Assert.True(book.TryGet(new IntPtr(1), out _));
        Assert.True(book.TryGet(new IntPtr(3), out _));
        Assert.Equal(2, book.Count);
        Assert.Equal(1, book.CellsOf(TableA));
        Assert.Equal(0, book.CellsOf(TableC));
        Assert.Equal(2, book.TableCount);
        Assert.Equal(0, book.RemoveFeature(SquadFeature.Jadedness));
    }

    [Fact]
    [Trait("req", "REQ-CORE-08")]
    public void ClearEmptiesTheBook()
    {
        SquadCellBook book = new(4, 16);
        Assert.True(book.Add(TableA, new IntPtr(1), SquadCellKind.Condition, SquadFeature.Condition));
        Assert.True(book.Add(TableB, new IntPtr(2), SquadCellKind.Fatigue, SquadFeature.Jadedness));

        book.Clear();

        Assert.Equal(0, book.Count);
        Assert.Equal(0, book.TableCount);
        Assert.Equal(0, book.CellsOf(TableA));
        Assert.False(book.TryGet(new IntPtr(1), out _));
        Assert.True(book.Add(TableC, new IntPtr(1), SquadCellKind.Condition, SquadFeature.Condition));
    }

    [Theory]
    [Trait("req", "REQ-PERF-01")]
    [InlineData(0, 1)]
    [InlineData(1, 0)]
    [InlineData(-1, 1)]
    [InlineData(1, -1)]
    public void LimitsMustBeAtLeastOne(int tableLimit, int tableCellLimit)
    {
        _ = Assert.Throws<ArgumentOutOfRangeException>(() => new SquadCellBook(tableLimit, tableCellLimit));
    }

    [Fact]
    [Trait("req", "REQ-PERF-01")]
    public void ALookupAllocatesNothing()
    {
        SquadCellBook book = new(4, 64);
        for (int i = 1; i <= 50; i++)
        {
            Assert.True(book.Add(TableA, new IntPtr(i), SquadCellKind.Condition, SquadFeature.Condition));
        }

        _ = book.TryGet(new IntPtr(1), out _);

        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 200; i++)
        {
            _ = book.TryGet(new IntPtr(i), out _);
        }

        Assert.Equal(before, GC.GetAllocatedBytesForCurrentThread());
    }
}
