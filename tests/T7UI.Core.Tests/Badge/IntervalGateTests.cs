// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core.Badge;

using Xunit;

namespace T7UI.Core.Tests.Badge;

public sealed class IntervalGateTests
{
    [Fact]
    [Trait("req", "REQ-PERF-01")]
    public void FirstCallPasses()
    {
        IntervalGate gate = new(0.5);

        Assert.True(gate.TryPass(100.0));
    }

    [Fact]
    [Trait("req", "REQ-PERF-01")]
    public void CallsInsideTheIntervalAreHeld()
    {
        IntervalGate gate = new(0.5);
        _ = gate.TryPass(100.0);

        Assert.False(gate.TryPass(100.0));
        Assert.False(gate.TryPass(100.2));
        Assert.False(gate.TryPass(100.49));
        Assert.True(gate.TryPass(100.5));
        Assert.False(gate.TryPass(100.6));
    }

    [Fact]
    [Trait("req", "REQ-PERF-01")]
    public void ResetLetsTheNextCallPass()
    {
        IntervalGate gate = new(1.0);
        _ = gate.TryPass(10.0);

        gate.Reset();

        Assert.True(gate.TryPass(10.1));
    }

    [Fact]
    [Trait("req", "REQ-CORE-03")]
    public void ClockGoingBackDoesNotStallTheGate()
    {
        IntervalGate gate = new(1.0);
        _ = gate.TryPass(500.0);

        Assert.True(gate.TryPass(2.0));
        Assert.False(gate.TryPass(2.5));
    }

    [Theory]
    [InlineData(0.0)]
    [InlineData(-1.0)]
    [InlineData(double.NaN)]
    [Trait("req", "REQ-CORE-03")]
    public void IntervalMustBePositive(double interval)
    {
        _ = Assert.Throws<ArgumentOutOfRangeException>(() => new IntervalGate(interval));
    }
}
