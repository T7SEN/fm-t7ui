// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core.Badge;
using T7UI.Core.Settings;

using Xunit;

namespace T7UI.Core.Tests.Badge;

public sealed class BadgeTextTests
{
    [Fact]
    [Trait("req", "REQ-HEALTH-02")]
    public void MainMenuLine()
    {
        Assert.Equal("T7UI badge shown on the main menu", BadgeText.ShownLine(BadgePlace.MainMenu));
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-03")]
    public void TopBarLine()
    {
        Assert.Equal("T7UI badge shown in the top bar", BadgeText.ShownLine(BadgePlace.TopBar));
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-07")]
    public void BackdropLineNamesTheColourOrSaysItIsNotReadable()
    {
        RgbaColour red = new(0xCD, 0x07, 0x13, 0xFF);
        RgbaColour darkRed = new(0x80, 0x00, 0x0A, 0xFF);
        const string NotReadable = "T7UI badge top bar colour not readable; the icon takes the bar's text colour";

        Assert.Equal("T7UI badge top bar colour #CD0713FF", BadgeText.BackdropLine(red, red));
        Assert.Equal("T7UI badge top bar colour #CD0713FF to #80000AFF", BadgeText.BackdropLine(red, darkRed));
        Assert.Equal(NotReadable, BadgeText.BackdropLine(null, null));
        Assert.Equal(NotReadable, BadgeText.BackdropLine(red, null));
        Assert.Equal(NotReadable, BadgeText.BackdropLine(null, red));
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-05")]
    public void PanelWordsAreSet()
    {
        Assert.Equal("T7UI health", BadgeText.PanelTitle);
        Assert.Equal("Copy", BadgeText.Copy);
        Assert.Equal("Copied", BadgeText.Copied);
        Assert.Equal("Close", BadgeText.Close);
        Assert.False(string.IsNullOrWhiteSpace(BadgeText.IssueHeading));
    }
}
