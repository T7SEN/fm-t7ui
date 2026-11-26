// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core.StaffNumbers;

using Xunit;

namespace T7UI.Core.Tests.StaffNumbers;

public sealed class RetryBackoffTests
{
    [Fact]
    [Trait("req", "REQ-PERF-01")]
    public void TheFirstAttemptRunsAtOnce()
    {
        RetryBackoff backoff = new(120, 960);
        Assert.True(backoff.TryStart(5));
    }

    [Fact]
    [Trait("req", "REQ-PERF-01")]
    public void NoSecondAttemptRunsInsideTheInterval()
    {
        RetryBackoff backoff = new(120, 960);
        Assert.True(backoff.TryStart(100));
        _ = backoff.Fail();
        Assert.False(backoff.TryStart(101));
        Assert.False(backoff.TryStart(339));
        Assert.True(backoff.TryStart(340));
    }

    [Fact]
    [Trait("req", "REQ-PERF-01")]
    public void EachFailureDoublesTheIntervalUpToTheCap()
    {
        RetryBackoff backoff = new(120, 960);
        Assert.Equal(120, backoff.Interval);
        Assert.False(backoff.Fail());
        Assert.Equal(240, backoff.Interval);
        Assert.False(backoff.Fail());
        Assert.Equal(480, backoff.Interval);
        Assert.True(backoff.Fail());
        Assert.Equal(960, backoff.Interval);
        Assert.False(backoff.Fail());
        Assert.Equal(960, backoff.Interval);
    }

    [Fact]
    [Trait("req", "REQ-PERF-01")]
    public void TheCapIsReportedOnlyTheFirstTime()
    {
        RetryBackoff backoff = new(100, 150);
        Assert.True(backoff.Fail());
        backoff.Succeed();
        Assert.False(backoff.Fail());
    }

    [Fact]
    [Trait("req", "REQ-PERF-01")]
    public void ASuccessStartsAgainFromTheFirstInterval()
    {
        RetryBackoff backoff = new(120, 960);
        _ = backoff.Fail();
        _ = backoff.Fail();
        backoff.Succeed();
        Assert.Equal(120, backoff.Interval);
        Assert.True(backoff.TryStart(0));
        Assert.False(backoff.TryStart(119));
    }

    [Fact]
    [Trait("req", "REQ-PERF-01")]
    public void AResetMakesTheNextAttemptDueAtOnce()
    {
        RetryBackoff backoff = new(120, 960);
        Assert.True(backoff.TryStart(10));
        _ = backoff.Fail();
        backoff.Reset();
        Assert.Equal(120, backoff.Interval);
        Assert.True(backoff.TryStart(11));
    }

    [Theory]
    [Trait("req", "REQ-PERF-01")]
    [InlineData(0, 10)]
    [InlineData(-1, 10)]
    [InlineData(20, 10)]
    public void ABadIntervalIsRefused(int first, int max)
    {
        _ = Assert.Throws<ArgumentOutOfRangeException>(() => new RetryBackoff(first, max));
    }
}
