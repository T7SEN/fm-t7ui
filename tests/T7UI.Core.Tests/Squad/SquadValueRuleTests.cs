// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core.Squad;

using Xunit;

namespace T7UI.Core.Tests.Squad;

public sealed class SquadValueRuleTests
{
    [Theory]
    [Trait("req", "REQ-SQUAD-01")]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(50)]
    [InlineData(99)]
    [InlineData(100)]
    public void AConditionFrom0To100IsANumber(long value)
    {
        Assert.Equal(SquadDisplay.Number, SquadValueRule.Decide(SquadCellKind.Condition, true, value));
    }

    [Theory]
    [Trait("req", "REQ-SQUAD-03")]
    [InlineData(-1)]
    [InlineData(-2)]
    [InlineData(101)]
    [InlineData(long.MinValue)]
    [InlineData(long.MaxValue)]
    public void AnInjuredOrOutOfRangeConditionKeepsTheGameIcon(long value)
    {
        Assert.Equal(SquadDisplay.GameIcon, SquadValueRule.Decide(SquadCellKind.Condition, true, value));
    }

    [Theory]
    [Trait("req", "REQ-SQUAD-02")]
    [InlineData(0, SquadDisplay.Number)]
    [InlineData(100, SquadDisplay.Number)]
    [InlineData(45, SquadDisplay.Number)]
    [InlineData(-1, SquadDisplay.GameIcon)]
    [InlineData(101, SquadDisplay.GameIcon)]
    [InlineData(int.MaxValue, SquadDisplay.GameIcon)]
    public void SharpnessIsANumberFrom0To100(long value, SquadDisplay expected)
    {
        Assert.Equal(expected, SquadValueRule.Decide(SquadCellKind.Sharpness, true, value));
    }

    [Theory]
    [Trait("req", "REQ-SQUAD-06")]
    [InlineData(-500, SquadDisplay.Number)]
    [InlineData(0, SquadDisplay.Number)]
    [InlineData(740, SquadDisplay.Number)]
    [InlineData(1000, SquadDisplay.Number)]
    [InlineData(-501, SquadDisplay.GameIcon)]
    [InlineData(1001, SquadDisplay.GameIcon)]
    [InlineData(short.MinValue, SquadDisplay.GameIcon)]
    [InlineData(short.MaxValue, SquadDisplay.GameIcon)]
    public void FatigueIsANumberOnTheJadednessScale(long value, SquadDisplay expected)
    {
        Assert.Equal(expected, SquadValueRule.Decide(SquadCellKind.Fatigue, true, value));
    }

    [Theory]
    [Trait("req", "REQ-SQUAD-01")]
    [InlineData(SquadCellKind.Condition, 50)]
    [InlineData(SquadCellKind.Condition, 0)]
    [InlineData(SquadCellKind.Sharpness, 50)]
    [InlineData(SquadCellKind.Fatigue, 0)]
    [InlineData(SquadCellKind.Fatigue, -500)]
    public void AValueThatIsNotWholeKeepsTheGameIcon(SquadCellKind kind, long value)
    {
        Assert.Equal(SquadDisplay.GameIcon, SquadValueRule.Decide(kind, false, value));
    }

    [Theory]
    [Trait("req", "REQ-SQUAD-04")]
    [InlineData(SquadCellKind.MoraleWord, true)]
    [InlineData(SquadCellKind.MoraleWord, false)]
    [InlineData(SquadCellKind.MoraleIcon, true)]
    [InlineData(SquadCellKind.None, true)]
    [InlineData(SquadCellKind.None, false)]
    [InlineData((SquadCellKind)99, true)]
    public void KindsWithoutAValueRuleThrow(SquadCellKind kind, bool isWhole)
    {
        _ = Assert.Throws<ArgumentOutOfRangeException>(() => SquadValueRule.Decide(kind, isWhole, 50));
    }

    [Fact]
    [Trait("req", "REQ-PERF-01")]
    public void DecidingAllocatesNothing()
    {
        _ = SquadValueRule.Decide(SquadCellKind.Fatigue, true, 10);

        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = -600; i < 1100; i++)
        {
            _ = SquadValueRule.Decide(SquadCellKind.Condition, true, i);
            _ = SquadValueRule.Decide(SquadCellKind.Sharpness, true, i);
            _ = SquadValueRule.Decide(SquadCellKind.Fatigue, (i & 1) == 0, i);
        }

        Assert.Equal(before, GC.GetAllocatedBytesForCurrentThread());
    }
}
