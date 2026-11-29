// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core;

using Xunit;

namespace T7UI.Core.Tests;

public sealed class QuietPeriodTests
{
    [Fact]
    [Trait("req", "REQ-SET-02")]
    public void NothingIsDueBeforeAMark()
    {
        QuietPeriod quiet = new(500);

        Assert.False(quiet.TakeIfDue(10_000));
    }

    [Fact]
    [Trait("req", "REQ-SET-02")]
    public void NotDueUntilTheQuietTimeHasPassed()
    {
        QuietPeriod quiet = new(500);
        quiet.Mark(1_000);

        Assert.False(quiet.TakeIfDue(1_499));
        Assert.True(quiet.TakeIfDue(1_500));
    }

    [Fact]
    [Trait("req", "REQ-SET-02")]
    public void ADueMarkIsTakenOnce()
    {
        QuietPeriod quiet = new(500);
        quiet.Mark(1_000);
        _ = quiet.TakeIfDue(2_000);

        Assert.False(quiet.TakeIfDue(3_000));
    }

    [Fact]
    [Trait("req", "REQ-SET-02")]
    public void ANewMarkRestartsTheQuietTime()
    {
        QuietPeriod quiet = new(500);
        quiet.Mark(1_000);
        quiet.Mark(1_400);

        Assert.False(quiet.TakeIfDue(1_600));
        Assert.True(quiet.TakeIfDue(1_900));
    }

    [Fact]
    [Trait("req", "REQ-SET-02")]
    public void AMarkAtTimeZeroStillCounts()
    {
        QuietPeriod quiet = new(500);
        quiet.Mark(0);

        Assert.True(quiet.TakeIfDue(500));
    }
}
