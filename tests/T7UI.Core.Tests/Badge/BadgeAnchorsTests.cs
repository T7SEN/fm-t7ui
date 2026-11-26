// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core.Badge;

using Xunit;

namespace T7UI.Core.Tests.Badge;

public sealed class BadgeAnchorsTests
{
    [Theory]
    [InlineData("fm-header")]
    [InlineData("fmc-header")]
    [Trait("req", "REQ-HEALTH-02")]
    public void ButtonRowUnderEitherHeaderIsTheMainMenuHost(string header)
    {
        Assert.True(BadgeAnchors.IsMainMenuHost("button_container", header));
    }

    [Theory]
    [InlineData("button_container", "home_button_container")]
    [InlineData("button_container", null)]
    [InlineData("Button_Container", "fm-header")]
    [InlineData(null, "fm-header")]
    [InlineData("logo_container", "fm-header")]
    [Trait("req", "REQ-CORE-05")]
    public void OtherRowsAreNotTheMainMenuHost(string? name, string? parent)
    {
        Assert.False(BadgeAnchors.IsMainMenuHost(name, parent));
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-02")]
    public void MainMenuBadgeGoesFirstInTheRow()
    {
        Assert.Equal(int.MaxValue, BadgeAnchors.InsertIndex(BadgePlace.MainMenu, -1));
        Assert.Equal(int.MaxValue, BadgeAnchors.InsertIndex(BadgePlace.MainMenu, 3));
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-03")]
    public void TopBarBadgeGoesJustBeforeTheAnchorGroup()
    {
        Assert.Equal(0, BadgeAnchors.InsertIndex(BadgePlace.TopBar, 0));
        Assert.Equal(2, BadgeAnchors.InsertIndex(BadgePlace.TopBar, 2));
    }

    [Fact]
    [Trait("req", "REQ-CORE-05")]
    public void TopBarWithoutTheAnchorHasNoPlace()
    {
        Assert.Equal(-1, BadgeAnchors.InsertIndex(BadgePlace.TopBar, -1));
    }

    [Fact]
    [Trait("req", "REQ-SET-07")]
    public void EachPlaceSearchesItsOwnLayer()
    {
        Assert.Equal("Menu", BadgeAnchors.LayerOf(BadgePlace.MainMenu));
        Assert.Equal("MenuTitle", BadgeAnchors.LayerOf(BadgePlace.TopBar));
    }
}
