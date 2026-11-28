// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core.MergedTechnicals;

using Xunit;

namespace T7UI.Core.Tests.MergedTechnicals;

public sealed class RowCoverTests
{
    private static readonly int[] Exact = { 2, 0, 1 };
    private static readonly int[] WithExtras = { -1, 2, 0, 3, 1, 7 };
    private static readonly int[] Missing = { 0, 2, 5 };
    private static readonly int[] Twice = { 0, 1, 1, 2 };
    private static readonly int[] OnlyExtras = { -1, 3 };

    [Fact]
    [Trait("req", "REQ-PLAYER-03")]
    public void EveryIndexOnceCoversTheList()
    {
        Assert.True(RowCover.IsCovered(Exact, 3));
    }

    [Fact]
    [Trait("req", "REQ-PLAYER-03")]
    public void ExtraElementsOutOfRangeAreIgnored()
    {
        Assert.True(RowCover.IsCovered(WithExtras, 3));
        Assert.Equal(RowSlot.Extra, RowCover.Classify(-1, 3, seen: false));
        Assert.Equal(RowSlot.Extra, RowCover.Classify(3, 3, seen: false));
    }

    [Fact]
    [Trait("req", "REQ-PLAYER-03")]
    public void AMissingOrRepeatedIndexDoesNotCover()
    {
        Assert.False(RowCover.IsCovered(Missing, 3));
        Assert.False(RowCover.IsCovered(Twice, 3));
        Assert.False(RowCover.IsCovered(OnlyExtras, 3));
        Assert.Equal(RowSlot.Duplicate, RowCover.Classify(1, 3, seen: true));
        Assert.Equal(RowSlot.Take, RowCover.Classify(1, 3, seen: false));
    }

    [Fact]
    [Trait("req", "REQ-PLAYER-03")]
    public void AnEmptyListIsNeverComplete()
    {
        Assert.False(RowCover.IsComplete(0, 0));
        Assert.True(RowCover.IsComplete(3, 3));
        Assert.False(RowCover.IsCovered(Exact, 0));
        _ = Assert.Throws<ArgumentNullException>(() => RowCover.IsCovered(null!, 1));
    }
}
