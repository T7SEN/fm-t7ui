// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core.Badge;
using T7UI.Core.Health;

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
    public void PanelSurfacesAreOpaqueSoContrastHoldsOverAnyScreen()
    {
        Assert.Equal(0xFF, BadgePalette.BlockSurface.A);
        Assert.Equal(0xFF, BadgePalette.PanelSurface.A);
    }
}
