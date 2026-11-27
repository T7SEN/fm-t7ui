// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core.Settings;

using Xunit;

namespace T7UI.Core.Tests.Settings;

public sealed class ColourBandsTests
{
    private static readonly RgbaColour Grey = new(158, 158, 158, 255);
    private static readonly RgbaColour White = new(255, 255, 255, 255);
    private static readonly RgbaColour Green = new(76, 175, 80, 255);
    private static readonly RgbaColour Orange = new(255, 152, 0, 255);

    private static readonly ColourBands KRoll93Style = new(new[] { 6, 11, 16 }, new[] { Grey, White, Green, Orange });

    private static readonly int[] ZeroThreshold = { 0 };

    [Theory]
    [Trait("req", "REQ-COL-03")]
    [InlineData(1)]
    [InlineData(5)]
    public void BelowTheFirstThresholdIsTheFirstColour(int value)
    {
        Assert.Equal(Grey, KRoll93Style.For(value));
    }

    [Theory]
    [Trait("req", "REQ-COL-03")]
    [InlineData(6, 255)]
    [InlineData(10, 255)]
    [InlineData(11, 175)]
    [InlineData(15, 175)]
    public void ThresholdStartsItsBand(int value, int green)
    {
        Assert.Equal(green, KRoll93Style.For(value).G);
    }

    [Theory]
    [Trait("req", "REQ-COL-03")]
    [InlineData(16)]
    [InlineData(20)]
    [InlineData(int.MaxValue)]
    public void AtOrAboveTheLastThresholdIsTheLastColour(int value)
    {
        Assert.Equal(Orange, KRoll93Style.For(value));
    }

    [Fact]
    [Trait("req", "REQ-SET-01")]
    public void OneThresholdMakesTwoBands()
    {
        ColourBands bands = new(ZeroThreshold, new[] { Grey, Green });

        Assert.Equal(Grey, bands.For(-500));
        Assert.Equal(Grey, bands.For(-1));
        Assert.Equal(Green, bands.For(0));
        Assert.Equal(Green, bands.For(1000));
    }

    [Theory]
    [Trait("req", "REQ-COL-03")]
    [InlineData(int.MinValue, 0)]
    [InlineData(5, 0)]
    [InlineData(6, 1)]
    [InlineData(10, 1)]
    [InlineData(11, 2)]
    [InlineData(15, 2)]
    [InlineData(16, 3)]
    [InlineData(int.MaxValue, 3)]
    public void IndexOfIsTheBandForPicksTheColourFrom(int value, int expected)
    {
        int index = KRoll93Style.IndexOf(value);

        Assert.Equal(expected, index);
        Assert.Equal(KRoll93Style.Colours[index], KRoll93Style.For(value));
    }
}
