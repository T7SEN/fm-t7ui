// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core;

using Xunit;

namespace T7UI.Core.Tests;

public sealed class FeatureGuardTests
{
    [Fact]
    [Trait("req", "REQ-CORE-03")]
    public void NewFeatureIsNotDisabled()
    {
        FeatureGuard guard = new();

        Assert.False(guard.IsDisabled("staff-profile"));
    }

    [Fact]
    [Trait("req", "REQ-CORE-04")]
    public void FirstFailureDisablesTheFeatureAndGivesTheDisabledLine()
    {
        FeatureGuard guard = new();

        string? line = guard.RecordFailure("staff-profile", "InvalidOperationException", "T7UI test throw");

        Assert.True(guard.IsDisabled("staff-profile"));
        Assert.Equal("T7UI staff-profile disabled: InvalidOperationException: T7UI test throw", line);
    }

    [Fact]
    [Trait("req", "REQ-CORE-03")]
    public void LaterFailuresOfTheSameFeatureGiveNoLine()
    {
        FeatureGuard guard = new();
        _ = guard.RecordFailure("staff-table", "InvalidOperationException", "first");

        Assert.Null(guard.RecordFailure("staff-table", "NullReferenceException", "second"));
    }

    [Fact]
    [Trait("req", "REQ-CORE-04")]
    public void FailureOfOneFeatureLeavesTheOthersOn()
    {
        FeatureGuard guard = new();
        _ = guard.RecordFailure("staff-table", "InvalidOperationException", "T7UI test throw");

        Assert.False(guard.IsDisabled("staff-profile"));
        Assert.False(guard.IsDisabled("jadedness"));
    }

    [Fact]
    [Trait("req", "REQ-CORE-03")]
    public void MultiLineMessageBecomesOneLogLine()
    {
        FeatureGuard guard = new();

        string? line = guard.RecordFailure("dump", "Il2CppException", "first line\r\n  at Some.Frame()\n  at Other.Frame()");

        Assert.Equal("T7UI dump disabled: Il2CppException: first line at Some.Frame() at Other.Frame()", line);
    }
}
