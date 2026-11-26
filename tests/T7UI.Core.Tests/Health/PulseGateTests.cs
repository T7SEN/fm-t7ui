// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core.Health;

using Xunit;

namespace T7UI.Core.Tests.Health;

public sealed class PulseGateTests
{
    [Fact]
    [Trait("req", "REQ-HEALTH-04")]
    public void FirstObservationOfBadPulses()
    {
        PulseGate gate = new();

        Assert.True(gate.Observe(BadgeLevel.Bad));
    }

    [Theory]
    [Trait("req", "REQ-HEALTH-04")]
    [InlineData(BadgeLevel.Good)]
    [InlineData(BadgeLevel.Warn)]
    public void FirstObservationOfAnyOtherLevelDoesNotPulse(BadgeLevel level)
    {
        PulseGate gate = new();

        Assert.False(gate.Observe(level));
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-04")]
    public void StayingBadDoesNotPulseAgain()
    {
        PulseGate gate = new();
        _ = gate.Observe(BadgeLevel.Bad);

        Assert.False(gate.Observe(BadgeLevel.Bad));
        Assert.False(gate.Observe(BadgeLevel.Bad));
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-04")]
    public void TurningBadFromWarnPulses()
    {
        PulseGate gate = new();
        _ = gate.Observe(BadgeLevel.Good);
        _ = gate.Observe(BadgeLevel.Warn);

        Assert.True(gate.Observe(BadgeLevel.Bad));
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-04")]
    public void TurningBadAgainAfterARecoveryPulsesAgain()
    {
        PulseGate gate = new();
        _ = gate.Observe(BadgeLevel.Bad);
        _ = gate.Observe(BadgeLevel.Good);

        Assert.True(gate.Observe(BadgeLevel.Bad));
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-04")]
    public void OtherChangesNeverPulse()
    {
        PulseGate gate = new();

        Assert.False(gate.Observe(BadgeLevel.Good));
        Assert.False(gate.Observe(BadgeLevel.Warn));
        Assert.False(gate.Observe(BadgeLevel.Good));
        _ = gate.Observe(BadgeLevel.Bad);
        Assert.False(gate.Observe(BadgeLevel.Warn));
    }
}
