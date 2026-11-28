// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core.MergedTechnicals;

using Xunit;

namespace T7UI.Core.Tests.MergedTechnicals;

public sealed class ItemsKeyTests
{
    [Fact]
    [Trait("req", "REQ-PLAYER-01")]
    public void TheSameCountFirstAndLastItemAreTheSameItems()
    {
        ItemsKey before = new(10, 0x1000, 0x2000);

        Assert.True(before.SameItems(new ItemsKey(10, 0x1000, 0x2000)));
    }

    [Fact]
    [Trait("req", "REQ-PLAYER-01")]
    public void AnotherCountOrItemIsNewData()
    {
        ItemsKey before = new(10, 0x1000, 0x2000);

        Assert.False(before.SameItems(new ItemsKey(9, 0x1000, 0x2000)));
        Assert.False(before.SameItems(new ItemsKey(10, 0x1008, 0x2000)));
        Assert.False(before.SameItems(new ItemsKey(10, 0x1000, 0x2008)));
    }

    [Fact]
    [Trait("req", "REQ-PLAYER-01")]
    public void AKeyNeverTakenMatchesNothing()
    {
        Assert.False(ItemsKey.None.SameItems(ItemsKey.None));
        Assert.False(ItemsKey.None.SameItems(new ItemsKey(0, 0, 0)));
        Assert.True(new ItemsKey(0, 0, 0).SameItems(new ItemsKey(0, 0, 0)));
    }
}
