// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core.MergedTechnicals;

using Xunit;

namespace T7UI.Core.Tests.MergedTechnicals;

public sealed class RowCoverTests
{
    [Fact]
    [Trait("req", "REQ-PLAYER-03")]
    public void ExtraElementsOutOfRangeAreIgnored()
    {
        Assert.Equal(RowSlot.Extra, RowCover.Classify(-1, 3, seen: false));
        Assert.Equal(RowSlot.Extra, RowCover.Classify(3, 3, seen: false));
    }

    [Fact]
    [Trait("req", "REQ-PLAYER-03")]
    public void AnIndexIsTakenOnce()
    {
        Assert.Equal(RowSlot.Take, RowCover.Classify(1, 3, seen: false));
        Assert.Equal(RowSlot.Duplicate, RowCover.Classify(1, 3, seen: true));
    }

    [Fact]
    [Trait("req", "REQ-PLAYER-03")]
    public void OnlyEveryItemOfAListWithItemsIsComplete()
    {
        Assert.True(RowCover.IsComplete(3, 3));
        Assert.False(RowCover.IsComplete(2, 3));
        Assert.False(RowCover.IsComplete(0, 0));
    }
}
