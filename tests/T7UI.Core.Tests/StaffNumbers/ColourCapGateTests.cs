// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core.StaffNumbers;

using Xunit;

namespace T7UI.Core.Tests.StaffNumbers;

public sealed class ColourCapGateTests
{
    [Fact]
    [Trait("req", "REQ-PERF-01")]
    public void ANewGateIsNotFullAndNeverAsksForARetry()
    {
        ColourCapGate gate = new(3);

        Assert.False(gate.Full);
        for (int i = 0; i < 10; i++)
        {
            Assert.False(gate.Tick());
        }
    }

    [Fact]
    [Trait("req", "REQ-PERF-01")]
    public void AFullGateAsksForARetryOnceEveryIntervalFrames()
    {
        ColourCapGate gate = new(3);
        gate.MarkFull();

        Assert.False(gate.Tick());
        Assert.False(gate.Tick());
        Assert.True(gate.Tick());
        Assert.False(gate.Tick());
        Assert.False(gate.Tick());
        Assert.True(gate.Tick());
        Assert.True(gate.Full);
    }

    [Fact]
    [Trait("req", "REQ-COL-02")]
    public void ReleasingEndsTheRetries()
    {
        ColourCapGate gate = new(2);
        gate.MarkFull();
        _ = gate.Tick();

        gate.Release();

        Assert.False(gate.Full);
        Assert.False(gate.Tick());
        Assert.False(gate.Tick());
    }

    [Fact]
    [Trait("req", "REQ-PERF-01")]
    public void MarkingFullAgainStartsTheIntervalAgain()
    {
        ColourCapGate gate = new(2);
        gate.MarkFull();
        _ = gate.Tick();

        gate.MarkFull();

        Assert.False(gate.Tick());
        Assert.True(gate.Tick());
    }

    [Theory]
    [Trait("req", "REQ-PERF-01")]
    [InlineData(0)]
    [InlineData(-5)]
    public void TheIntervalMustBePositive(int frames)
    {
        _ = Assert.Throws<ArgumentOutOfRangeException>(() => new ColourCapGate(frames));
    }
}
