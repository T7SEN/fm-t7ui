// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core.MergedTechnicals;

using Xunit;

namespace T7UI.Core.Tests.MergedTechnicals;

public sealed class OnceKeysTests
{
    [Fact]
    [Trait("req", "REQ-PERF-01")]
    public void AKeyIsFirstOnlyOnce()
    {
        OnceKeys once = new(4);

        Assert.True(once.First("merged Person/Technical"));
        Assert.False(once.First("merged Person/Technical"));
        Assert.True(once.First("merged player/Technicalk"));
    }

    [Fact]
    [Trait("req", "REQ-PERF-01")]
    public void PastTheLimitNothingMoreIsFirst()
    {
        OnceKeys once = new(2);
        _ = once.First("a");
        _ = once.First("b");

        Assert.False(once.First("c"));
        Assert.False(once.First(null!));
        _ = Assert.Throws<ArgumentOutOfRangeException>(() => new OnceKeys(0));
    }
}
