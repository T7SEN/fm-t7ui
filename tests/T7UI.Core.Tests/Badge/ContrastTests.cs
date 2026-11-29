// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core.Badge;
using T7UI.Core.Settings;

using Xunit;

namespace T7UI.Core.Tests.Badge;

public sealed class ContrastTests
{
    private static readonly RgbaColour Black = new(0, 0, 0, 0xFF);
    private static readonly RgbaColour White = new(0xFF, 0xFF, 0xFF, 0xFF);

    [Fact]
    [Trait("req", "REQ-HEALTH-07")]
    public void BlackOnWhiteIsTwentyOne()
    {
        Assert.Equal(21.0, Contrast.Ratio(Black, White), 6);
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-07")]
    public void SameColourIsOne()
    {
        RgbaColour grey = new(0x80, 0x80, 0x80, 0xFF);

        Assert.Equal(1.0, Contrast.Ratio(grey, grey), 6);
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-07")]
    public void OrderDoesNotMatter()
    {
        RgbaColour red = new(0xFD, 0x53, 0x53, 0xFF);

        Assert.Equal(Contrast.Ratio(red, Black), Contrast.Ratio(Black, red), 9);
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-07")]
    public void LuminanceUsesTheSrgbCurve()
    {
        // Mid grey 0x77 against white is the usual example just under 4.5:1 (about 4.48:1).
        RgbaColour grey = new(0x77, 0x77, 0x77, 0xFF);

        Assert.Equal(0.0, Contrast.Luminance(Black), 9);
        Assert.Equal(1.0, Contrast.Luminance(White), 9);
        Assert.InRange(Contrast.Ratio(grey, White), 4.47, 4.49);
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-07")]
    public void AlphaIsIgnored()
    {
        RgbaColour clearWhite = new(0xFF, 0xFF, 0xFF, 0);

        Assert.Equal(21.0, Contrast.Ratio(Black, clearWhite), 6);
    }
}
