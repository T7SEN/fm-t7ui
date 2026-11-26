// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core.Badge;

using Xunit;

namespace T7UI.Core.Tests.Badge;

public sealed class PanelPlacementTests
{
    [Fact]
    [Trait("req", "REQ-HEALTH-05")]
    public void OpensBelowWithRightEdgesLinedUp()
    {
        bool placed = PanelPlacement.TryPlace(1500, 20, 120, 32, 1920, 1080, 440, out PanelPlacement p);

        Assert.True(placed);
        Assert.False(p.Above);
        Assert.Equal(1500 + 120 - 440, p.Left);
        Assert.Equal(20 + 32 + PanelPlacement.Gap, p.Edge);
        Assert.Equal(440, p.Width);
        Assert.Equal(1080 - 52 - PanelPlacement.Gap - PanelPlacement.Margin, p.MaxHeight);
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-05")]
    public void NoRoomAboveOrBelowGivesNoPlacement()
    {
        bool placed = PanelPlacement.TryPlace(100, 10, 120, 32, 1920, 40, 440, out _);

        Assert.False(placed);
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-05")]
    public void StaysInsideTheLeftEdge()
    {
        _ = PanelPlacement.TryPlace(10, 20, 100, 32, 1920, 1080, 440, out PanelPlacement p);

        Assert.Equal(PanelPlacement.Margin, p.Left);
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-05")]
    public void StaysInsideTheRightEdge()
    {
        _ = PanelPlacement.TryPlace(1900, 20, 100, 32, 1920, 1080, 440, out PanelPlacement p);

        Assert.Equal(1920 - PanelPlacement.Margin - 440, p.Left);
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-05")]
    public void NarrowScreenShrinksThePanel()
    {
        _ = PanelPlacement.TryPlace(100, 20, 100, 32, 300, 600, 440, out PanelPlacement p);

        Assert.Equal(300 - (2 * PanelPlacement.Margin), p.Width);
        Assert.Equal(PanelPlacement.Margin, p.Left);
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-05")]
    public void BadgeNearTheBottomOpensAbove()
    {
        _ = PanelPlacement.TryPlace(1500, 1000, 120, 32, 1920, 1080, 440, out PanelPlacement p);

        Assert.True(p.Above);
        Assert.Equal(1080 - 1000 + PanelPlacement.Gap, p.Edge);
        Assert.Equal(1000 - PanelPlacement.Gap - PanelPlacement.Margin, p.MaxHeight);
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-05")]
    public void EnoughRoomBelowKeepsItBelowEvenWithMoreAbove()
    {
        _ = PanelPlacement.TryPlace(1500, 700, 120, 32, 1920, 1080, 440, out PanelPlacement p);

        Assert.False(p.Above);
    }

    [Theory]
    [InlineData(float.NaN, 20, 120, 32, 1920, 1080, 440)]
    [InlineData(1500, 20, 120, 32, float.NaN, 1080, 440)]
    [InlineData(1500, 20, 120, 32, 1920, 0, 440)]
    [InlineData(1500, 20, 0, 32, 1920, 1080, 440)]
    [InlineData(1500, 20, 120, 32, 1920, 1080, 0)]
    [InlineData(5, 5, 4, 4, 10, 1080, 440)]
    [Trait("req", "REQ-HEALTH-06")]
    public void UnknownOrTooSmallSizesAreRefused(float left, float top, float width, float height, float layerWidth, float layerHeight, float panelWidth)
    {
        Assert.False(PanelPlacement.TryPlace(left, top, width, height, layerWidth, layerHeight, panelWidth, out _));
    }
}
