// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core.MatchTiles;

using Xunit;

namespace T7UI.Core.Tests.MatchTiles;

public sealed class MatchTileBookTests
{
    private static readonly IntPtr ListA = new(1000);
    private static readonly IntPtr ListB = new(2000);

    [Fact]
    [Trait("req", "REQ-PERF-01")]
    public void AnAddedTextIsFoundWithItsTag()
    {
        MatchTileBook book = new(4, 4);
        Assert.True(book.Add(ListA, new IntPtr(1), MatchTileKind.Expanded));

        Assert.True(book.TryGet(new IntPtr(1), out MatchTileTag tag));
        Assert.Equal(MatchTileKind.Expanded, tag.Kind);
        Assert.Equal(ListA, tag.List);
        Assert.Equal(1, book.Count);
        Assert.Equal(1, book.ListCount);
    }

    [Fact]
    [Trait("req", "REQ-CORE-03")]
    public void ZeroPointersAndNoKindAreRefused()
    {
        MatchTileBook book = new(4, 4);
        Assert.False(book.Add(IntPtr.Zero, new IntPtr(1), MatchTileKind.Expanded));
        Assert.False(book.Add(ListA, IntPtr.Zero, MatchTileKind.Expanded));
        Assert.False(book.Add(ListA, new IntPtr(1), MatchTileKind.None));
        Assert.False(book.Add(ListA, new IntPtr(1), (MatchTileKind)99));
        Assert.False(book.TryGet(IntPtr.Zero, out _));
        Assert.Equal(0, book.Count);
    }

    [Fact]
    [Trait("req", "REQ-PERF-01")]
    public void TheListLimitRefusesANewList()
    {
        MatchTileBook book = new(1, 4);
        Assert.True(book.Add(ListA, new IntPtr(1), MatchTileKind.Expanded));
        Assert.False(book.Add(ListB, new IntPtr(2), MatchTileKind.Collapsed));
        Assert.True(book.Add(ListA, new IntPtr(3), MatchTileKind.Expanded));
    }

    [Fact]
    [Trait("req", "REQ-PERF-01")]
    public void TheTextLimitRefusesAnotherTextOfTheList()
    {
        MatchTileBook book = new(4, 2);
        Assert.True(book.Add(ListA, new IntPtr(1), MatchTileKind.Expanded));
        Assert.True(book.Add(ListA, new IntPtr(2), MatchTileKind.Expanded));
        Assert.False(book.Add(ListA, new IntPtr(3), MatchTileKind.Expanded));
        Assert.Equal(2, book.TextsOf(ListA));
    }

    [Fact]
    [Trait("req", "REQ-CORE-08")]
    public void DroppingAListForgetsAllItsTextsAndNamesThem()
    {
        MatchTileBook book = new(4, 4);
        _ = book.Add(ListA, new IntPtr(1), MatchTileKind.Expanded);
        _ = book.Add(ListA, new IntPtr(2), MatchTileKind.Expanded);
        _ = book.Add(ListB, new IntPtr(3), MatchTileKind.Collapsed);
        List<IntPtr> removed = new() { new IntPtr(42) };

        Assert.Equal(2, book.DropList(ListA, removed));
        Assert.Equal(new[] { new IntPtr(1), new IntPtr(2) }, removed);
        Assert.False(book.TryGet(new IntPtr(1), out _));
        Assert.True(book.TryGet(new IntPtr(3), out _));
        Assert.Equal(1, book.ListCount);
        Assert.Equal(0, book.DropList(ListA, removed));
        Assert.Empty(removed);
    }

    [Fact]
    [Trait("req", "REQ-CORE-08")]
    public void RemovingTheLastTextOfAListFreesTheList()
    {
        MatchTileBook book = new(1, 4);
        _ = book.Add(ListA, new IntPtr(1), MatchTileKind.Expanded);
        Assert.True(book.Remove(new IntPtr(1)));
        Assert.False(book.Remove(new IntPtr(1)));
        Assert.Equal(0, book.ListCount);
        Assert.True(book.Add(ListB, new IntPtr(2), MatchTileKind.Collapsed));
    }

    [Fact]
    [Trait("req", "REQ-CORE-08")]
    public void AReusedAddressMovesToItsNewList()
    {
        MatchTileBook book = new(4, 4);
        _ = book.Add(ListA, new IntPtr(1), MatchTileKind.Expanded);
        Assert.True(book.Add(ListB, new IntPtr(1), MatchTileKind.Collapsed));

        Assert.True(book.TryGet(new IntPtr(1), out MatchTileTag tag));
        Assert.Equal(ListB, tag.List);
        Assert.Equal(MatchTileKind.Collapsed, tag.Kind);
        Assert.Equal(0, book.TextsOf(ListA));
        Assert.Equal(1, book.ListCount);
    }

    [Fact]
    [Trait("req", "REQ-CORE-08")]
    public void ClearEmptiesTheBook()
    {
        MatchTileBook book = new(4, 4);
        _ = book.Add(ListA, new IntPtr(1), MatchTileKind.Expanded);
        book.Clear();
        Assert.Equal(0, book.Count);
        Assert.Equal(0, book.ListCount);
    }

    [Theory]
    [Trait("req", "REQ-CORE-03")]
    [InlineData(0, 1)]
    [InlineData(1, 0)]
    public void LimitsBelowOneAreRefused(int lists, int texts)
    {
        _ = Assert.Throws<ArgumentOutOfRangeException>(() => new MatchTileBook(lists, texts));
    }

    [Fact]
    [Trait("req", "REQ-CORE-03")]
    public void DropListNeedsAList()
    {
        MatchTileBook book = new(1, 1);
        _ = Assert.Throws<ArgumentNullException>(() => book.DropList(ListA, null!));
    }
}
