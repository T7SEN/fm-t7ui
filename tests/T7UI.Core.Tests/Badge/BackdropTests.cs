// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core.Badge;
using T7UI.Core.Settings;

using Xunit;

namespace T7UI.Core.Tests.Badge;

public sealed class BackdropTests
{
    private static readonly RgbaColour ClubRed = new(0xCD, 0x07, 0x13, 0xFF);
    private static readonly RgbaColour Clear = new(0x12, 0x34, 0x56, 0x00);

    [Fact]
    [Trait("req", "REQ-HEALTH-07")]
    public void NothingSeenIsUnknown()
    {
        Backdrop empty = default;

        Assert.False(empty.IsSolid);
        Assert.Null(empty.Colour);
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-07")]
    public void ClearLayersAreSkippedAndASolidLayerGivesItsColour()
    {
        Backdrop backdrop = default(Backdrop).Under(Clear).Under(Clear).Under(ClubRed);

        Assert.True(backdrop.IsSolid);
        Assert.Equal(ClubRed, backdrop.Colour);
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-07")]
    public void LayersBehindASolidColourDoNotChangeIt()
    {
        Backdrop backdrop = default(Backdrop).Under(ClubRed).Under(new RgbaColour(0xFF, 0xFF, 0xFF, 0xFF));

        Assert.Equal(ClubRed, backdrop.Colour);
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-07")]
    public void HalfSeeThroughBlackOverWhiteGivesMiddleGrey()
    {
        Backdrop backdrop = default(Backdrop)
            .Under(new RgbaColour(0x00, 0x00, 0x00, 0x80))
            .Under(new RgbaColour(0xFF, 0xFF, 0xFF, 0xFF));

        Assert.Equal(new RgbaColour(0x7F, 0x7F, 0x7F, 0xFF), backdrop.Colour);
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-07")]
    public void OnlySeeThroughLayersStayUnknown()
    {
        Backdrop backdrop = default(Backdrop)
            .Under(new RgbaColour(0x00, 0x00, 0x00, 0x80))
            .Under(new RgbaColour(0x20, 0x20, 0x20, 0x80));

        Assert.False(backdrop.IsSolid);
        Assert.Null(backdrop.Colour);
    }
}
