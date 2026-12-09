// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core.Settings;

using Xunit;

namespace T7UI.Core.Tests.Settings;

public sealed class SettingsTextTests
{
    private static readonly string[] ConditionAndJadedness = { "Condition", "Jadedness" };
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
            "T7UI settings: Colours.ConditionThresholds ignored, keeping the last good value: needs 4 colours for 3 thresholds",
            SettingsText.Ignored("Colours", "ConditionThresholds", "needs 4 colours for 3 thresholds"));
    }

    [Fact]
    [Trait("req", "REQ-SET-02")]
    public void IgnoredLineStaysOnOneLine()
    {
        Assert.Equal(
            "T7UI settings: Colours.JadednessColours ignored, keeping the last good value: needs 5 colours for 4 thresholds",
            SettingsText.Ignored("Colours", "JadednessColours", "needs 5 colours\r\nfor\t4 thresholds\n"));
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
        string line = SettingsText.Snapshot(true, Array.Empty<string>(), Array.Empty<string>(), ScreenSwitches.AllOn, true, true);

        Assert.Equal(
            "T7UI settings debug: Enabled true, colour overrides none, features off none, screens off none, badge main menu on, top bar on",
            line);
    }

    [Fact]
    [Trait("req", "REQ-SET-05")]
    public void SnapshotNamesWhatIsChanged()
    {
        ScreenSwitches screens = ScreenSwitches.AllOn.With(Screen.TacticsTable, false).With(Screen.SquadTable, false);

        string line = SettingsText.Snapshot(false, ConditionAndJadedness, MatchTilesOnly, screens, false, true);

        Assert.Equal(
            "T7UI settings debug: Enabled false, colour overrides Condition, Jadedness, features off MatchTiles, screens off SquadTable, TacticsTable, badge main menu off, top bar on",
            line);
    }

    [Fact]
    [Trait("req", "REQ-SET-05")]
    public void SnapshotTakesNullListsAsNone()
    {
        string line = SettingsText.Snapshot(true, null, null, default, true, false);

        Assert.Contains("Enabled true, colour overrides none, features off none", line, StringComparison.Ordinal);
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

    [Fact]
    [Trait("req", "REQ-SET-05")]
    public void OnOffWords()
    {
        Assert.Equal("on", SettingsText.OnOff(true));
        Assert.Equal("off", SettingsText.OnOff(false));
    }
}
