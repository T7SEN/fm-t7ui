// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core.Settings;

using Xunit;

namespace T7UI.Core.Tests.Settings;

public sealed class SettingsTextTests
{
    private static readonly string[] AttributeAndJadedness = { "Attribute", "Jadedness" };
    private static readonly string[] MatchTilesOnly = { "MatchTiles" };
    private static readonly string[] ConditionOnly = { "Condition" };
    private static readonly string[] ConditionAndSharpness = { "Condition", "Sharpness" };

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

    [Fact]
    [Trait("req", "REQ-SET-05")]
    public void DebugLinesAreFixed()
    {
        Assert.Equal("T7UI debug log on", SettingsText.DebugOn);
        Assert.Equal("T7UI debug log off", SettingsText.DebugOff);
    }

    [Fact]
    [Trait("req", "REQ-SET-05")]
    public void SnapshotWithDefaultsSaysNoneForEveryList()
    {
        string line = SettingsText.Snapshot(true, Preset.Game, Array.Empty<string>(), Array.Empty<string>(), ScreenSwitches.AllOn, true, true);

        Assert.Equal(
            "T7UI settings debug: Enabled true, Preset Game, colour overrides none, features off none, screens off none, badge main menu on, top bar on",
            line);
    }

    [Fact]
    [Trait("req", "REQ-SET-05")]
    public void SnapshotNamesWhatIsChanged()
    {
        ScreenSwitches screens = ScreenSwitches.AllOn.With(Screen.TacticsTable, false).With(Screen.StaffProfile, false);

        string line = SettingsText.Snapshot(false, Preset.ColourBlindSafe, AttributeAndJadedness, MatchTilesOnly, screens, false, true);

        Assert.Equal(
            "T7UI settings debug: Enabled false, Preset ColourBlindSafe, colour overrides Attribute, Jadedness, features off MatchTiles, screens off StaffProfile, TacticsTable, badge main menu off, top bar on",
            line);
    }

    [Fact]
    [Trait("req", "REQ-SET-05")]
    public void SnapshotTakesNullListsAsNone()
    {
        string line = SettingsText.Snapshot(true, Preset.KRoll93Style, null, null, default, true, false);

        Assert.Contains("Preset KRoll93Style, colour overrides none, features off none", line, StringComparison.Ordinal);
        Assert.EndsWith("top bar off", line, StringComparison.Ordinal);
    }

    [Fact]
    [Trait("req", "REQ-SET-05")]
    public void ListOrNoneJoinsWithCommas()
    {
        Assert.Equal("none", SettingsText.ListOrNone(null));
        Assert.Equal("none", SettingsText.ListOrNone(Array.Empty<string>()));
        Assert.Equal("Condition", SettingsText.ListOrNone(ConditionOnly));
        Assert.Equal("Condition, Sharpness", SettingsText.ListOrNone(ConditionAndSharpness));
    }

    [Theory]
    [Trait("req", "REQ-COL-02")]
    [InlineData(Preset.Game, "Game")]
    [InlineData(Preset.KRoll93Style, "KRoll93Style")]
    [InlineData(Preset.ColourBlindSafe, "ColourBlindSafe")]
    [InlineData((Preset)7, "unknown")]
    public void PresetNameIsTheSettingsName(Preset preset, string name)
    {
        Assert.Equal(name, SettingsText.PresetName(preset));
    }

    [Fact]
    [Trait("req", "REQ-SET-05")]
    public void OnOffWords()
    {
        Assert.Equal("on", SettingsText.OnOff(true));
        Assert.Equal("off", SettingsText.OnOff(false));
    }
}
