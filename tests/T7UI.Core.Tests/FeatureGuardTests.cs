// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core;

using Xunit;

namespace T7UI.Core.Tests;

public sealed class FeatureGuardTests
{
    [Fact]
    [Trait("req", "REQ-CORE-04")]
    public void DefaultThresholdIsThreeErrors()
    {
        Assert.Equal(3, FeatureGuard.DefaultThreshold);
        Assert.Equal(3, new FeatureGuard().Threshold);
        Assert.Equal(5, new FeatureGuard(5).Threshold);
    }

    [Theory]
    [Trait("req", "REQ-CORE-04")]
    [InlineData(0)]
    [InlineData(-1)]
    public void ThresholdBelowOneIsRefused(int threshold)
    {
        _ = Assert.Throws<ArgumentOutOfRangeException>(() => new FeatureGuard(threshold));
    }

    [Fact]
    [Trait("req", "REQ-CORE-03")]
    public void NewFeatureIsOnWithNoErrors()
    {
        FeatureGuard guard = new();

        Assert.False(guard.IsDisabled("squad-condition"));
        Assert.Equal(0, guard.FailureCount("squad-condition"));
    }

    [Fact]
    [Trait("req", "REQ-CORE-03")]
    public void FirstErrorGivesOnlyTheErrorLine()
    {
        FeatureGuard guard = new();

        GuardOutcome outcome = guard.RecordFailure("squad-condition", "InvalidOperationException", "T7UI test throw");

        Assert.Equal("T7UI squad-condition error: InvalidOperationException: T7UI test throw", outcome.ErrorLine);
        Assert.Null(outcome.DisabledLine);
        Assert.Null(outcome.Reason);
        Assert.False(outcome.JustDisabled);
        Assert.False(guard.IsDisabled("squad-condition"));
        Assert.Equal(1, guard.FailureCount("squad-condition"));
    }

    [Fact]
    [Trait("req", "REQ-CORE-03")]
    public void ErrorsBetweenTheFirstAndTheThresholdGiveNothing()
    {
        FeatureGuard guard = new(4);
        _ = guard.RecordFailure("squad-condition", "InvalidOperationException", "first");

        GuardOutcome second = guard.RecordFailure("squad-condition", "InvalidOperationException", "second");
        GuardOutcome third = guard.RecordFailure("squad-condition", "InvalidOperationException", "third");

        Assert.Equal(default, second);
        Assert.Equal(default, third);
        Assert.False(guard.IsDisabled("squad-condition"));
        Assert.Equal(3, guard.FailureCount("squad-condition"));
    }

    [Fact]
    [Trait("req", "REQ-CORE-04")]
    public void ErrorThatReachesTheThresholdSwitchesTheFeatureOff()
    {
        FeatureGuard guard = new();
        _ = guard.RecordFailure("squad-condition", "InvalidOperationException", "first");
        _ = guard.RecordFailure("squad-condition", "InvalidOperationException", "second");

        GuardOutcome outcome = guard.RecordFailure("squad-condition", "NullReferenceException", "third");

        Assert.Null(outcome.ErrorLine);
        Assert.Equal("T7UI squad-condition disabled: NullReferenceException: third", outcome.DisabledLine);
        Assert.Equal("NullReferenceException: third", outcome.Reason);
        Assert.True(outcome.JustDisabled);
        Assert.True(guard.IsDisabled("squad-condition"));
        Assert.Equal(3, guard.FailureCount("squad-condition"));
    }

    [Fact]
    [Trait("req", "REQ-CORE-04")]
    public void ThresholdOfOneGivesOnlyTheDisabledLine()
    {
        FeatureGuard guard = new(1);

        GuardOutcome outcome = guard.RecordFailure("badge", "InvalidOperationException", "T7UI test throw");

        Assert.Null(outcome.ErrorLine);
        Assert.Equal("T7UI badge disabled: InvalidOperationException: T7UI test throw", outcome.DisabledLine);
        Assert.Equal("InvalidOperationException: T7UI test throw", outcome.Reason);
        Assert.True(guard.IsDisabled("badge"));
    }

    [Fact]
    [Trait("req", "REQ-CORE-03")]
    public void ErrorsAfterTheSwitchOffGiveNothingAndAreNotCounted()
    {
        FeatureGuard guard = new(2);
        _ = guard.RecordFailure("badge", "InvalidOperationException", "first");
        _ = guard.RecordFailure("badge", "InvalidOperationException", "second");

        GuardOutcome later = guard.RecordFailure("badge", "InvalidOperationException", "third");

        Assert.Equal(default, later);
        Assert.Equal(2, guard.FailureCount("badge"));
    }

    [Fact]
    [Trait("req", "REQ-CORE-04")]
    public void ErrorsOfOneFeatureLeaveTheOthersOn()
    {
        FeatureGuard guard = new(1);
        _ = guard.RecordFailure("squad-condition", "InvalidOperationException", "T7UI test throw");

        Assert.False(guard.IsDisabled("jadedness"));
        Assert.False(guard.IsDisabled("jadedness"));
        Assert.Equal(0, guard.FailureCount("jadedness"));
    }

    [Fact]
    [Trait("req", "REQ-CORE-04")]
    public void EachFeatureCountsItsOwnErrors()
    {
        FeatureGuard guard = new(2);
        _ = guard.RecordFailure("squad-condition", "InvalidOperationException", "a");

        GuardOutcome other = guard.RecordFailure("jadedness", "InvalidOperationException", "b");

        Assert.NotNull(other.ErrorLine);
        Assert.False(guard.IsDisabled("squad-condition"));
        Assert.False(guard.IsDisabled("jadedness"));
    }

    [Fact]
    [Trait("req", "REQ-CORE-03")]
    public void MultiLineMessageBecomesOneLine()
    {
        FeatureGuard guard = new(1);

        GuardOutcome outcome = guard.RecordFailure("dump", "Il2CppException", "first line\r\n  at Some.Frame()\n  at Other.Frame()");

        Assert.Equal("T7UI dump disabled: Il2CppException: first line at Some.Frame() at Other.Frame()", outcome.DisabledLine);
        Assert.Equal("Il2CppException: first line at Some.Frame() at Other.Frame()", outcome.Reason);
    }

    [Fact]
    [Trait("req", "REQ-CORE-03")]
    public void MultiLineMessageInTheErrorLineBecomesOneLine()
    {
        FeatureGuard guard = new();

        GuardOutcome outcome = guard.RecordFailure("dump", "Il2CppException", "first line\n\tat Some.Frame()");

        Assert.Equal("T7UI dump error: Il2CppException: first line at Some.Frame()", outcome.ErrorLine);
    }

    [Fact]
    [Trait("req", "REQ-CORE-03")]
    public void NullMessageIsAccepted()
    {
        FeatureGuard guard = new();

        GuardOutcome outcome = guard.RecordFailure("dump", "Il2CppException", null);

        Assert.NotNull(outcome.ErrorLine);
        Assert.StartsWith("T7UI dump error: Il2CppException:", outcome.ErrorLine, StringComparison.Ordinal);
    }

    [Fact]
    [Trait("req", "REQ-CORE-04")]
    public void DisableSwitchesTheFeatureOffWithoutAnError()
    {
        FeatureGuard guard = new();

        Assert.True(guard.Disable("jadedness"));
        Assert.True(guard.IsDisabled("jadedness"));
        Assert.Equal(0, guard.FailureCount("jadedness"));
        Assert.False(guard.IsDisabled("squad-condition"));
    }

    [Fact]
    [Trait("req", "REQ-CORE-04")]
    public void DisableOfADisabledFeatureReturnsFalse()
    {
        FeatureGuard guard = new(1);
        _ = guard.RecordFailure("badge", "InvalidOperationException", "x");
        _ = guard.Disable("jadedness");

        Assert.False(guard.Disable("badge"));
        Assert.False(guard.Disable("jadedness"));
    }

    [Fact]
    [Trait("req", "REQ-CORE-03")]
    public void ErrorsOfAFeatureSwitchedOffThroughDisableGiveNothing()
    {
        FeatureGuard guard = new(1);
        _ = guard.Disable("jadedness");

        GuardOutcome outcome = guard.RecordFailure("jadedness", "InvalidOperationException", "x");

        Assert.Equal(default, outcome);
        Assert.Equal(0, guard.FailureCount("jadedness"));
    }

    [Fact]
    [Trait("req", "REQ-CORE-04")]
    public void ErrorsFromManyThreadsSwitchTheFeatureOffExactlyOnce()
    {
        FeatureGuard guard = new();
        int errorLines = 0;
        int disabledLines = 0;

        _ = Parallel.For(0, 2000, i =>
        {
            GuardOutcome outcome = guard.RecordFailure("badge", "InvalidOperationException", "x");
            if (outcome.ErrorLine is not null)
            {
                _ = Interlocked.Increment(ref errorLines);
            }

            if (outcome.DisabledLine is not null)
            {
                _ = Interlocked.Increment(ref disabledLines);
            }

            _ = guard.IsDisabled(i % 2 == 0 ? "badge" : "jadedness");
        });

        Assert.Equal(1, errorLines);
        Assert.Equal(1, disabledLines);
        Assert.Equal(FeatureGuard.DefaultThreshold, guard.FailureCount("badge"));
        Assert.True(guard.IsDisabled("badge"));
        Assert.False(guard.IsDisabled("jadedness"));
    }
}
