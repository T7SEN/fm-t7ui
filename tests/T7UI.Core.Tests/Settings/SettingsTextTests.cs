// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core.Settings;

using Xunit;

namespace T7UI.Core.Tests.Settings;

public sealed class SettingsTextTests
{
    [Fact]
    [Trait("req", "REQ-SET-02")]
    public void ReloadLineIsFixed()
    {
        Assert.Equal("T7UI settings reloaded", SettingsText.Reloaded);
    }

    [Fact]
    [Trait("req", "REQ-SET-02")]
    public void IgnoredLineNamesTheKeyAndTheProblem()
    {
        Assert.Equal(
            "T7UI settings: Colours.AttributeThresholds ignored, keeping the last good value: needs 4 colours for 3 thresholds",
            SettingsText.Ignored("Colours", "AttributeThresholds", "needs 4 colours for 3 thresholds"));
    }

    [Fact]
    [Trait("req", "REQ-SET-02")]
    public void IgnoredLineStaysOnOneLine()
    {
        Assert.Equal(
            "T7UI settings: General.Preset ignored, keeping the last good value: not one of Game, KRoll93Style",
            SettingsText.Ignored("General", "Preset", "not one of\r\nGame,\tKRoll93Style\n"));
    }
}
