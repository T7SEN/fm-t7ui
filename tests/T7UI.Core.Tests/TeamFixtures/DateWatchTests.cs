// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core.TeamFixtures;

using Xunit;

namespace T7UI.Core.Tests.TeamFixtures;

public sealed class DateWatchTests
{
    [Fact]
    [Trait("req", "REQ-FIX-05")]
    public void TheLimitIsSixtySteps()
    {
        Assert.Equal(60, DateWatch.Limit);
    }

    [Fact]
    [Trait("req", "REQ-FIX-05")]
    public void FiftyNineStepsWithTheDateMissingDoNotSwitchOff()
    {
        DateWatch watch = new();
        for (int i = 0; i < DateWatch.Limit - 1; i++)
        {
            Assert.False(watch.Step(dateOnlyMissing: true, anyFull: false));
        }
    }

    [Fact]
    [Trait("req", "REQ-FIX-05")]
    public void TheSixtiethStepInARowSwitchesOff()
    {
        DateWatch watch = new();
        StepMissing(watch, DateWatch.Limit - 1);

        Assert.True(watch.Step(dateOnlyMissing: true, anyFull: false));
    }

    [Fact]
    [Trait("req", "REQ-FIX-05")]
    public void ItSwitchesOffOnlyOnce()
    {
        DateWatch watch = new();
        StepMissing(watch, DateWatch.Limit);

        Assert.False(watch.Step(dateOnlyMissing: true, anyFull: false));
        Assert.False(watch.Step(dateOnlyMissing: true, anyFull: false));
    }

    [Fact]
    [Trait("req", "REQ-FIX-05")]
    public void AStepWithNoDateMissingStartsTheCountAgain()
    {
        DateWatch watch = new();
        StepMissing(watch, DateWatch.Limit - 1);
        Assert.False(watch.Step(dateOnlyMissing: false, anyFull: false));

        StepMissing(watch, DateWatch.Limit - 1);
        Assert.True(watch.Step(dateOnlyMissing: true, anyFull: false));
    }

    [Fact]
    [Trait("req", "REQ-FIX-05")]
    public void AFullRowEndsTheWatchForGood()
    {
        DateWatch watch = new();
        StepMissing(watch, DateWatch.Limit - 1);
        Assert.False(watch.Step(dateOnlyMissing: true, anyFull: true));

        for (int i = 0; i < DateWatch.Limit * 2; i++)
        {
            Assert.False(watch.Step(dateOnlyMissing: true, anyFull: false));
        }
    }

    [Fact]
    [Trait("req", "REQ-FIX-05")]
    public void ResetStartsTheWatchAgain()
    {
        DateWatch watch = new();
        Assert.False(watch.Step(dateOnlyMissing: false, anyFull: true));
        watch.Reset();

        StepMissing(watch, DateWatch.Limit - 1);
        Assert.True(watch.Step(dateOnlyMissing: true, anyFull: false));
    }

    [Fact]
    [Trait("req", "REQ-FIX-05")]
    public void ResetClearsACountPartWay()
    {
        DateWatch watch = new();
        StepMissing(watch, DateWatch.Limit - 1);
        watch.Reset();

        Assert.False(watch.Step(dateOnlyMissing: true, anyFull: false));
    }

    [Fact]
    [Trait("req", "REQ-FIX-05")]
    public void StepAllocatesNothing()
    {
        DateWatch watch = new();
        watch.Step(dateOnlyMissing: true, anyFull: false);

        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 1000; i++)
        {
            watch.Step(dateOnlyMissing: (i & 1) == 0, anyFull: false);
        }

        Assert.Equal(before, GC.GetAllocatedBytesForCurrentThread());
    }

    private static void StepMissing(DateWatch watch, int count)
    {
        for (int i = 0; i < count; i++)
        {
            watch.Step(dateOnlyMissing: true, anyFull: false);
        }
    }
}
