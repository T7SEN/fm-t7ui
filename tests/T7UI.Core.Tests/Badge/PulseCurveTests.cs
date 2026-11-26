// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core.Badge;

using Xunit;

namespace T7UI.Core.Tests.Badge;

public sealed class PulseCurveTests
{
    [Theory]
    [InlineData(-1.0)]
    [InlineData(0.0)]
    [InlineData(0.6)]
    [InlineData(5.0)]
    [InlineData(double.NaN)]
    [Trait("req", "REQ-HEALTH-04")]
    public void OutsideThePulseTheScaleIsOne(double elapsed)
    {
        Assert.Equal(1f, PulseCurve.ScaleAt(elapsed));
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-04")]
    public void MiddleOfThePulseIsTheLargest()
    {
        Assert.Equal(1.15f, PulseCurve.ScaleAt(0.3), 4);
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-04")]
    public void PulseGrowsThenShrinks()
    {
        float early = PulseCurve.ScaleAt(0.1);
        float middle = PulseCurve.ScaleAt(0.3);
        float late = PulseCurve.ScaleAt(0.5);

        Assert.InRange(early, 1.01f, 1.14f);
        Assert.True(middle > early);
        Assert.True(middle > late);
        Assert.Equal(early, late, 4);
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-04")]
    public void ScaleNeverGoesBeyondThePeak()
    {
        for (int i = 0; i <= 600; i++)
        {
            float scale = PulseCurve.ScaleAt(i / 1000.0);
            Assert.InRange(scale, 1f, 1.1501f);
        }
    }

    [Theory]
    [InlineData(0.0, false)]
    [InlineData(0.59, false)]
    [InlineData(0.6, true)]
    [InlineData(10.0, true)]
    [InlineData(double.NaN, false)]
    [Trait("req", "REQ-HEALTH-04")]
    public void OverAfterTheFullDuration(double elapsed, bool over)
    {
        Assert.Equal(over, PulseCurve.IsOver(elapsed));
    }
}
