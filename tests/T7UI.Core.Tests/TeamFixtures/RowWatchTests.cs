// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core.TeamFixtures;

using Xunit;

namespace T7UI.Core.Tests.TeamFixtures;

public sealed class RowWatchTests
{
    [Fact]
    [Trait("req", "REQ-HEALTH-01")]
    public void TenStepsWithoutACompleteRowAreReportedOnce()
    {
        RowWatch watch = new();

        for (int i = 1; i < RowWatch.Limit; i++)
        {
            Assert.False(watch.Step(false));
        }

        Assert.True(watch.Step(false));
        Assert.False(watch.Step(false));
        Assert.Equal(10, RowWatch.Limit);
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-01")]
    public void ACompleteRowStartsTheWatchAgain()
    {
        RowWatch watch = new();
        for (int i = 1; i < RowWatch.Limit; i++)
        {
            _ = watch.Step(false);
        }

        Assert.False(watch.Step(true));
        Assert.False(watch.Step(false));
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-01")]
    public void ResetStartsTheWatchAgain()
    {
        RowWatch watch = new();
        for (int i = 1; i < RowWatch.Limit; i++)
        {
            _ = watch.Step(false);
        }

        watch.Reset();

        Assert.False(watch.Step(false));
    }
}
