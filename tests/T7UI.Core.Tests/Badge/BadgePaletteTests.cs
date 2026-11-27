// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core.Badge;
using T7UI.Core.Health;
using T7UI.Core.Settings;

using Xunit;

namespace T7UI.Core.Tests.Badge;

public sealed class BadgePaletteTests
{
    [Theory]
    [InlineData(BadgeLevel.Good)]
    [InlineData(BadgeLevel.Warn)]
    [InlineData(BadgeLevel.Bad)]
    [Trait("req", "REQ-HEALTH-07")]
    public void EveryIconColourIsReadableOnTheGamesDarkSurfaces(BadgeLevel level)
    {
        Assert.True(Contrast.Ratio(BadgePalette.IconColour(level), BadgePalette.BlockSurface) >= 4.5);
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-07")]
    public void TextIsReadableOnTheCopyBlock()
    {
        Assert.True(Contrast.Ratio(BadgePalette.Text, BadgePalette.BlockSurface) >= 7);
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-05")]
    public void PanelTextIsReadable()
    {
        Assert.True(Contrast.Ratio(BadgePalette.Text, BadgePalette.PanelSurface) >= 7);
        Assert.True(Contrast.Ratio(BadgePalette.TextSoft, BadgePalette.PanelSurface) >= 4.5);
        Assert.True(Contrast.Ratio(BadgePalette.TextSoft, BadgePalette.BlockSurface) >= 4.5);
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-02")]
    public void EachLevelHasItsOwnColour()
    {
        Assert.Equal(BadgePalette.Good, BadgePalette.IconColour(BadgeLevel.Good));
        Assert.Equal(BadgePalette.Warn, BadgePalette.IconColour(BadgeLevel.Warn));
        Assert.Equal(BadgePalette.Bad, BadgePalette.IconColour(BadgeLevel.Bad));
        Assert.NotEqual(BadgePalette.Good, BadgePalette.Warn);
        Assert.NotEqual(BadgePalette.Warn, BadgePalette.Bad);
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-07")]
    public void OnARedClubBarTheTickKeepsItsColourAndTheCrossTakesTheBarText()
    {
        RgbaColour redBar = new(0xCD, 0x07, 0x13, 0xFF);

        Assert.Equal(BadgePalette.Good, BadgePalette.IconColourOn(BadgeLevel.Good, redBar));
        Assert.Equal(BadgePalette.Warn, BadgePalette.IconColourOn(BadgeLevel.Warn, redBar));
        Assert.Null(BadgePalette.IconColourOn(BadgeLevel.Bad, redBar));
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-07")]
    public void OnAWhiteClubBarOnlyTheCrossKeepsItsColour()
    {
        RgbaColour whiteBar = new(0xFF, 0xFF, 0xFF, 0xFF);

        Assert.Null(BadgePalette.IconColourOn(BadgeLevel.Good, whiteBar));
        Assert.Null(BadgePalette.IconColourOn(BadgeLevel.Warn, whiteBar));
        Assert.Equal(BadgePalette.Bad, BadgePalette.IconColourOn(BadgeLevel.Bad, whiteBar));
    }

    [Theory]
    [InlineData(BadgeLevel.Good)]
    [InlineData(BadgeLevel.Warn)]
    [InlineData(BadgeLevel.Bad)]
    [Trait("req", "REQ-HEALTH-07")]
    public void OnANavyClubBarEveryIconKeepsItsColour(BadgeLevel level)
    {
        RgbaColour navyBar = new(0x13, 0x22, 0x57, 0xFF);

        Assert.Equal(BadgePalette.IconColour(level), BadgePalette.IconColourOn(level, navyBar));
    }

    [Theory]
    [InlineData(BadgeLevel.Good)]
    [InlineData(BadgeLevel.Warn)]
    [InlineData(BadgeLevel.Bad)]
    [Trait("req", "REQ-HEALTH-07")]
    public void AnUnknownBackdropGivesTheTextColour(BadgeLevel level)
    {
        Assert.Null(BadgePalette.IconColourOn(level, null));
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-07")]
    public void OnAGradientTheStateColourMustReadAtBothEnds()
    {
        RgbaColour navy = new(0x13, 0x22, 0x57, 0xFF);
        RgbaColour white = new(0xFF, 0xFF, 0xFF, 0xFF);

        Assert.Equal(BadgePalette.Good, BadgePalette.IconColourOn(BadgeLevel.Good, navy, navy));
        Assert.Null(BadgePalette.IconColourOn(BadgeLevel.Good, navy, white));
        Assert.Null(BadgePalette.IconColourOn(BadgeLevel.Good, white, navy));
        Assert.Null(BadgePalette.IconColourOn(BadgeLevel.Good, navy, null));
        Assert.Null(BadgePalette.IconColourOn(BadgeLevel.Good, null, navy));
    }

    [Theory]
    [InlineData(HealthKind.Ok)]
    [InlineData(HealthKind.Disabled)]
    [InlineData(HealthKind.Unverified)]
    [InlineData(HealthKind.Off)]
    [Trait("req", "REQ-HEALTH-05")]
    public void EveryRowIconColourReadsOnThePanel(HealthKind kind)
    {
        Assert.True(Contrast.Ratio(BadgePalette.RowIconColour(kind), BadgePalette.PanelSurface) >= BadgePalette.MinIconContrast);
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-05")]
    public void RowIconsUseTheStateColours()
    {
        Assert.Equal(BadgePalette.Good, BadgePalette.RowIconColour(HealthKind.Ok));
        Assert.Equal(BadgePalette.Bad, BadgePalette.RowIconColour(HealthKind.Disabled));
        Assert.Equal(BadgePalette.TextSoft, BadgePalette.RowIconColour(HealthKind.Unverified));
        Assert.Equal(BadgePalette.TextSoft, BadgePalette.RowIconColour(HealthKind.Off));
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-07")]
    public void PanelSurfacesAreOpaqueSoContrastHoldsOverAnyScreen()
    {
        Assert.Equal(0xFF, BadgePalette.BlockSurface.A);
        Assert.Equal(0xFF, BadgePalette.PanelSurface.A);
    }
}
