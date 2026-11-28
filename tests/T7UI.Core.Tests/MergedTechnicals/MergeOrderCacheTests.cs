// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core.MergedTechnicals;

using Xunit;

namespace T7UI.Core.Tests.MergedTechnicals;

public sealed class MergeOrderCacheTests
{
    private static readonly int[] Kept = { 2, 0, 1 };
    private static readonly int[] Repeated = { 0, 0, 1 };
    private static readonly int[] OneEntry = { 0 };
    private static readonly int[] TwoEntries = { 0, 1 };
    private static readonly int[] Swapped = { 1, 0 };

    [Fact]
    [Trait("req", "REQ-PLAYER-01")]
    public void AnOrderIsKeptPerSignatureAsACopy()
    {
        MergeOrderCache cache = new();
        int[] order = { 2, 0, 1, 99 };

        Assert.True(cache.Set(2, 1, order));
        order[0] = 7;

        Assert.True(cache.TryGet(2, 1, out int[] kept));
        Assert.Equal(Kept, kept);
        Assert.False(cache.TryGet(1, 2, out int[] none));
        Assert.Empty(none);
    }

    [Fact]
    [Trait("req", "REQ-CORE-05")]
    public void AnythingButAPermutationIsRefused()
    {
        MergeOrderCache cache = new();

        Assert.False(cache.Set(2, 1, Repeated));
        Assert.False(cache.Set(0, 1, OneEntry));
        Assert.False(cache.Set(2, 0, TwoEntries));
        Assert.False(cache.Set(2, 1, TwoEntries));
        Assert.Equal(0, cache.Count);
    }

    [Fact]
    [Trait("req", "REQ-PERF-01")]
    public void TheCacheIsBounded()
    {
        MergeOrderCache cache = new();
        for (int i = 1; i <= MergeOrderCache.MaxEntries; i++)
        {
            Assert.True(cache.Set(i, 1, Identity(i + 1)));
        }

        Assert.Equal(MergeOrderCache.MaxEntries, cache.Count);
        Assert.True(cache.Set(1, 1, Identity(2)));
        Assert.Equal(MergeOrderCache.MaxEntries, cache.Count);

        Assert.True(cache.Set(50, 1, Identity(51)));
        Assert.Equal(1, cache.Count);
    }

    [Fact]
    [Trait("req", "REQ-PLAYER-03")]
    public void ClearForgetsEveryOrder()
    {
        MergeOrderCache cache = new();
        _ = cache.Set(1, 1, Swapped);

        cache.Clear();

        Assert.False(cache.TryGet(1, 1, out _));
    }

    private static int[] Identity(int count)
    {
        int[] order = new int[count];
        for (int i = 0; i < count; i++)
        {
            order[i] = i;
        }

        return order;
    }
}
