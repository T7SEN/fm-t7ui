// SPDX-License-Identifier: GPL-3.0-only
using Xunit;

namespace T7UI.Core.Tests;

public sealed class PendingWaitTests
{
    [Theory]
    [Trait("req", "REQ-PERF-01")]
    [InlineData(100f, 100f, false)]
    [InlineData(100f, 110f, false)]
    [InlineData(100f, 110.5f, true)]
    [InlineData(0f, 10.5f, true)]
    public void ANewCellWaitsTenSecondsAtAnyFrameRate(float born, float now, bool over)
    {
        Assert.Equal(over, PendingWait.IsOver(born, now));
        Assert.Equal(10f, PendingWait.Seconds);
    }

    [Theory]
    [Trait("req", "REQ-PERF-01")]
    [InlineData(5f, 0.016f, 5.016f)]
    [InlineData(5f, 30f, 5.1f)]
    [InlineData(5f, -1f, 5f)]
    [InlineData(5f, float.NaN, 5f)]
    public void ALongPauseCountsAsOneSlowFrame(float clock, float frame, float expected)
    {
        // The game was minimised for half a minute: the cells still get their time after it.
        Assert.Equal(expected, PendingWait.Advance(clock, frame), 0.0001f);
    }

    [Theory]
    [Trait("req", "REQ-SQUAD-01")]
    [InlineData(100f, 105f, 105f, true)]
    [InlineData(100f, 109.99f, 110f, true)]
    [InlineData(100f, 110.2f, 110.9f, false)]
    [InlineData(100f, 110.2f, 111.3f, true)]
    [InlineData(100f, 500f, 500.5f, false)]
    [InlineData(100f, 500f, 501f, true)]
    public void AnEmptyRowIsLookedAtEveryFrameThenOnceASecond(float born, float looked, float now, bool due)
    {
        Assert.Equal(due, PendingWait.IsDue(born, looked, now));
    }
}
