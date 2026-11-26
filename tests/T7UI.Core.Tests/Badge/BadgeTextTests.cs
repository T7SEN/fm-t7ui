// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core.Badge;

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
