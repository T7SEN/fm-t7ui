// SPDX-License-Identifier: GPL-3.0-only
using System.Globalization;

using T7UI.Core.Squad;

using Xunit;

namespace T7UI.Core.Tests.Squad;

public sealed class SquadTextTests
{
    [Fact]
    [Trait("req", "REQ-SQUAD-01")]
    public void EveryPercentIsDigitsThenThePercentSign()
    {
        for (int value = 0; value <= 100; value++)
        {
            Assert.Equal(value.ToString(CultureInfo.InvariantCulture) + "%", SquadText.Percent(value));
        }
    }

    [Theory]
    [Trait("req", "REQ-SQUAD-01")]
    [InlineData(0, "0%")]
    [InlineData(7, "7%")]
    [InlineData(85, "85%")]
    [InlineData(100, "100%")]
    public void APercentHasNoSpace(int value, string expected)
    {
        Assert.Equal(expected, SquadText.Percent(value));
    }

    [Fact]
    [Trait("req", "REQ-PERF-01")]
    public void EachPercentIsTheSameStringOnEveryCall()
    {
        for (int value = 0; value <= 100; value++)
        {
            Assert.Same(SquadText.Percent(value), SquadText.Percent(value));
        }
    }

    [Theory]
    [Trait("req", "REQ-SQUAD-01")]
    [InlineData(-1)]
    [InlineData(101)]
    [InlineData(int.MinValue)]
    [InlineData(int.MaxValue)]
    public void APercentOutOfRangeThrows(int value)
    {
        _ = Assert.Throws<ArgumentOutOfRangeException>(() => SquadText.Percent(value));
    }

    [Fact]
    [Trait("req", "REQ-SQUAD-06")]
    public void EveryJadednessIsInvariantDigits()
    {
        for (int value = -500; value <= 1000; value++)
        {
            Assert.Equal(value.ToString(CultureInfo.InvariantCulture), SquadText.Jadedness(value));
        }
    }

    [Theory]
    [Trait("req", "REQ-SQUAD-06")]
    [InlineData(-500, "-500")]
    [InlineData(-125, "-125")]
    [InlineData(0, "0")]
    [InlineData(740, "740")]
    [InlineData(1000, "1000")]
    public void AJadednessReadsAsAPlainNumber(int value, string expected)
    {
        Assert.Equal(expected, SquadText.Jadedness(value));
    }

    [Fact]
    [Trait("req", "REQ-PERF-01")]
    public void EachJadednessIsTheSameStringOnEveryCall()
    {
        for (int value = -500; value <= 1000; value++)
        {
            Assert.Same(SquadText.Jadedness(value), SquadText.Jadedness(value));
        }
    }

    [Theory]
    [Trait("req", "REQ-SQUAD-06")]
    [InlineData(-501)]
    [InlineData(1001)]
    [InlineData(int.MinValue)]
    [InlineData(int.MaxValue)]
    public void AJadednessOutOfRangeThrows(int value)
    {
        _ = Assert.Throws<ArgumentOutOfRangeException>(() => SquadText.Jadedness(value));
    }

    [Fact]
    [Trait("req", "REQ-SQUAD-06")]
    public void TheWindowsNumberFormatDoesNotChangeTheText()
    {
        CultureInfo saved = CultureInfo.CurrentCulture;
        CultureInfo odd = (CultureInfo)CultureInfo.InvariantCulture.Clone();
        odd.NumberFormat.NegativeSign = "~";
        odd.NumberFormat.PercentSymbol = "pc";
        odd.NumberFormat.NativeDigits = new[] { "0", "1", "2", "3", "4", "5", "6", "7", "8", "9" };
        try
        {
            CultureInfo.CurrentCulture = odd;

            // The session's texts are usually made before this test runs, so the builders run
            // again here under the odd culture; only these calls can catch a lost invariant culture.
            string[] jadednesses = SquadText.MakeJadednesses();
            string[] percents = SquadText.MakePercents();
            Assert.Equal("-125", jadednesses[-125 + 500]);
            Assert.Equal("-500", jadednesses[0]);
            Assert.Equal("1000", jadednesses[^1]);
            Assert.Equal("42%", percents[42]);

            Assert.Equal("-125", SquadText.Jadedness(-125));
            Assert.Equal("-500", SquadText.For(SquadCellKind.Fatigue, -500));
            Assert.Equal("42%", SquadText.Percent(42));
        }
        finally
        {
            CultureInfo.CurrentCulture = saved;
        }
    }

    [Theory]
    [Trait("req", "REQ-SQUAD-01")]
    [InlineData(SquadCellKind.Condition, 0, "0%")]
    [InlineData(SquadCellKind.Condition, 100, "100%")]
    [InlineData(SquadCellKind.Sharpness, 64, "64%")]
    [InlineData(SquadCellKind.Fatigue, -500, "-500")]
    [InlineData(SquadCellKind.Fatigue, 1000, "1000")]
    public void ForPicksTheFormOfTheKind(SquadCellKind kind, int value, string expected)
    {
        Assert.Equal(expected, SquadText.For(kind, value));
    }

    [Fact]
    [Trait("req", "REQ-PERF-01")]
    public void ForGivesTheSameInstances()
    {
        Assert.Same(SquadText.Percent(73), SquadText.For(SquadCellKind.Condition, 73));
        Assert.Same(SquadText.Percent(73), SquadText.For(SquadCellKind.Sharpness, 73));
        Assert.Same(SquadText.Jadedness(73), SquadText.For(SquadCellKind.Fatigue, 73));
    }

    [Theory]
    [Trait("req", "REQ-SQUAD-01")]
    [InlineData(SquadCellKind.MoraleWord, 50)]
    [InlineData(SquadCellKind.None, 50)]
    [InlineData((SquadCellKind)99, 50)]
    [InlineData(SquadCellKind.Condition, -1)]
    [InlineData(SquadCellKind.Condition, 101)]
    [InlineData(SquadCellKind.Sharpness, 101)]
    [InlineData(SquadCellKind.Fatigue, -501)]
    [InlineData(SquadCellKind.Fatigue, 1001)]
    public void ForThrowsForOtherKindsOrValuesOutOfRange(SquadCellKind kind, int value)
    {
        _ = Assert.Throws<ArgumentOutOfRangeException>(() => SquadText.For(kind, value));
    }

    [Fact]
    [Trait("req", "REQ-PERF-01")]
    public void ForAllocatesNothing()
    {
        _ = SquadText.For(SquadCellKind.Condition, 1);
        _ = SquadText.For(SquadCellKind.Fatigue, 1);

        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int value = 0; value <= 100; value++)
        {
            _ = SquadText.For(SquadCellKind.Condition, value);
            _ = SquadText.For(SquadCellKind.Sharpness, value);
            _ = SquadText.For(SquadCellKind.Fatigue, value - 50);
        }

        Assert.Equal(before, GC.GetAllocatedBytesForCurrentThread());
    }

    [Theory]
    [Trait("req", "REQ-SQUAD-01")]
    [Trait("req", "REQ-SQUAD-06")]
    [InlineData(SquadCellKind.Condition)]
    [InlineData(SquadCellKind.Sharpness)]
    [InlineData(SquadCellKind.Fatigue)]
    public void EveryValueTheRuleShowsAsANumberHasAText(SquadCellKind kind)
    {
        // The rule and the text keep their own ranges; a number the rule lets through must never throw here.
        int shown = 0;
        for (int value = -2000; value <= 2000; value++)
        {
            if (SquadValueRule.Decide(kind, isWhole: true, value) == SquadDisplay.Number)
            {
                Assert.False(string.IsNullOrEmpty(SquadText.For(kind, value)));
                shown++;
            }
        }

        Assert.True(shown > 0);
    }
}
