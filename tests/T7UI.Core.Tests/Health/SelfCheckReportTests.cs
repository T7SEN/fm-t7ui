// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core;
using T7UI.Core.Health;
using T7UI.Core.Settings;

using Xunit;

namespace T7UI.Core.Tests.Health;

public sealed class SelfCheckReportTests
{
    private static readonly BuildId Build = BuildId.Create("27.1.1+2511875", "0.9.2562.0");
    private static readonly string[] AttributeAndCondition = { "Attribute", "Condition" };
    private static readonly string[] BrokenName = { "Attribute\nfake: row" };
    private static readonly string[] StaffSearchAndMatchTiles = { "staff-search", "match-tiles" };
    private static readonly string[] BrokenId = { "staff-search\nfake: row" };

    private static readonly FeatureRow[] MixedRows =
    {
        new(new FeatureInfo("badge", "Health badge", IsDev: false), new FeatureHealth(HealthKind.Ok, string.Empty)),
        new(new FeatureInfo("staff-numbers", "Staff numbers", IsDev: false), new FeatureHealth(HealthKind.Unverified, string.Empty)),
        new(new FeatureInfo("proof-staff-table", "Staff table proof", IsDev: true), new FeatureHealth(HealthKind.Disabled, "InvalidOperationException: T7UI test throw")),
        new(new FeatureInfo("jadedness", "Jadedness", IsDev: false), new FeatureHealth(HealthKind.Off, string.Empty)),
    };

    [Fact]
    [Trait("req", "REQ-HEALTH-01")]
    public void FileNameUsesTheFileSafeBuild()
    {
        Assert.Equal("selfcheck-27.1.1-2511875.txt", SelfCheckReport.FileName(Build));
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-01")]
    public void TextHasTheHeaderThenOneLinePerFeature()
    {
        HealthSummary summary = new(2, 3, BadgeLevel.Warn);

        string text = SelfCheckReport.Text("0.0.1", Build, "6.0.0-be.755+3fab71a", "2026-11-26 14:05:00", MixedRows, summary);

        Assert.Equal(
            "T7UI self-check\n"
            + "T7UI: 0.0.1\n"
            + "Game: 27.1.1+2511875\n"
            + "Store: GamePass 0.9.2562.0\n"
            + "BepInEx: 6.0.0-be.755+3fab71a\n"
            + "Written: 2026-11-26 14:05:00\n"
            + "Badge: T7UI ⚠ 2/3\n"
            + "\n"
            + "OK: badge (Health badge)\n"
            + "not checked yet: staff-numbers (Staff numbers)\n"
            + "disabled: proof-staff-table (Staff table proof (dev)): InvalidOperationException: T7UI test throw\n"
            + "off: jadedness (Jadedness)\n",
            text);
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-01")]
    public void TextWithNoFeaturesEndsAfterTheBlankLine()
    {
        string text = SelfCheckReport.Text("0.0.1", Build, "unknown", "2026-11-26 14:05:00", Array.Empty<FeatureRow>(), new HealthSummary(0, 0, BadgeLevel.Good));

        Assert.EndsWith("Badge: T7UI ✓ 0/0\n\n", text, StringComparison.Ordinal);
        Assert.DoesNotContain("\r", text, StringComparison.Ordinal);
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-01")]
    public void SummaryLineMatchesTheExample()
    {
        FeatureRow[] rows =
        {
            new(new FeatureInfo("badge", "Health badge", IsDev: false), new FeatureHealth(HealthKind.Unverified, string.Empty)),
        };

        string line = SelfCheckReport.SummaryLine(new HealthSummary(1, 1, BadgeLevel.Good), rows, "selfcheck-27.1.1-2511875.txt");

        Assert.Equal(
            "T7UI self-check: 1 of 1 working (0 OK, 1 not checked yet, 0 disabled, 0 off), report selfcheck-27.1.1-2511875.txt",
            line);
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-01")]
    public void SummaryLineLeavesOutRowsThatDoNotCountOnTheBadge()
    {
        FeatureRow[] rows =
        {
            new(new FeatureInfo("badge", "Health badge", IsDev: false, CountsOnBadge: false), new FeatureHealth(HealthKind.Ok, string.Empty)),
            new(new FeatureInfo("proof-staff-profile", "Staff profile proof", IsDev: true), new FeatureHealth(HealthKind.Unverified, string.Empty)),
        };

        string line = SelfCheckReport.SummaryLine(new HealthSummary(1, 1, BadgeLevel.Good), rows, "selfcheck-27.1.1-2511875.txt");

        Assert.Equal(
            "T7UI self-check: 1 of 1 working (0 OK, 1 not checked yet, 0 disabled, 0 off), report selfcheck-27.1.1-2511875.txt",
            line);
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-01")]
    public void SummaryLineCountsEachState()
    {
        string line = SelfCheckReport.SummaryLine(new HealthSummary(2, 3, BadgeLevel.Warn), MixedRows, "selfcheck-27.1.1-2511875.txt");

        Assert.Equal(
            "T7UI self-check: 2 of 3 working (1 OK, 1 not checked yet, 1 disabled, 1 off), report selfcheck-27.1.1-2511875.txt",
            line);
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-01")]
    public void TextWithSettingsListsThemAfterTheBadgeLine()
    {
        HealthSummary summary = new(2, 3, BadgeLevel.Warn);
        SettingsReport settings = new(
            Preset.KRoll93Style,
            AttributeAndCondition,
            ScreenSwitches.AllOn.With(Screen.PlayerTooltip, false),
            DebugLog: true);

        string text = SelfCheckReport.Text("0.0.1", Build, "6.0.0-be.755+3fab71a", "2026-11-28 10:00:00", MixedRows, summary, settings);

        Assert.Equal(
            "T7UI self-check\n"
            + "T7UI: 0.0.1\n"
            + "Game: 27.1.1+2511875\n"
            + "Store: GamePass 0.9.2562.0\n"
            + "BepInEx: 6.0.0-be.755+3fab71a\n"
            + "Written: 2026-11-28 10:00:00\n"
            + "Badge: T7UI ⚠ 2/3\n"
            + "Preset: KRoll93Style\n"
            + "Colour overrides: Attribute, Condition\n"
            + "Screens off: PlayerTooltip\n"
            + "Debug log: on\n"
            + "\n"
            + "OK: badge (Health badge)\n"
            + "not checked yet: staff-numbers (Staff numbers)\n"
            + "disabled: proof-staff-table (Staff table proof (dev)): InvalidOperationException: T7UI test throw\n"
            + "off: jadedness (Jadedness)\n",
            text);
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-01")]
    public void TextWithDefaultSettingsSaysNoneAndOff()
    {
        SettingsReport settings = new(Preset.Game, Array.Empty<string>(), ScreenSwitches.AllOn, DebugLog: false);

        string text = SelfCheckReport.Text("0.0.1", Build, "unknown", "2026-11-28 10:00:00", Array.Empty<FeatureRow>(), new HealthSummary(0, 0, BadgeLevel.Good), settings);

        Assert.EndsWith(
            "Badge: T7UI ✓ 0/0\n"
            + "Preset: Game\n"
            + "Colour overrides: none\n"
            + "Screens off: none\n"
            + "Debug log: off\n"
            + "\n",
            text,
            StringComparison.Ordinal);
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-01")]
    public void TextWithSettingsKeepsEachOnOneLine()
    {
        SettingsReport settings = new(Preset.Game, BrokenName, ScreenSwitches.AllOn, DebugLog: false);

        string text = SelfCheckReport.Text("0.0.1", Build, "unknown", "2026-11-28 10:00:00", Array.Empty<FeatureRow>(), new HealthSummary(0, 0, BadgeLevel.Good), settings);

        Assert.Contains("Colour overrides: Attribute fake: row\n", text, StringComparison.Ordinal);
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-01")]
    public void TextWithNullSettingsThrows()
    {
        _ = Assert.Throws<ArgumentNullException>(() =>
            SelfCheckReport.Text("0.0.1", Build, "unknown", "2026-11-28 10:00:00", Array.Empty<FeatureRow>(), new HealthSummary(0, 0, BadgeLevel.Good), null!));
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-01")]
    public void TextOfADryRunHasTheDevLineBetweenTheBadgeAndTheSettings()
    {
        SettingsReport settings = new(Preset.Game, Array.Empty<string>(), ScreenSwitches.AllOn, DebugLog: false);

        string text = SelfCheckReport.Text("0.0.1", Build, "6.0.0-be.755+3fab71a", "2026-11-29 10:00:00", MixedRows, new HealthSummary(2, 3, BadgeLevel.Warn), settings, StaffSearchAndMatchTiles);

        Assert.Equal(
            "T7UI self-check\n"
            + "T7UI: 0.0.1\n"
            + "Game: 27.1.1+2511875\n"
            + "Store: GamePass 0.9.2562.0\n"
            + "BepInEx: 6.0.0-be.755+3fab71a\n"
            + "Written: 2026-11-29 10:00:00\n"
            + "Badge: T7UI ⚠ 2/3\n"
            + "Dev: simulated missing anchors: staff-search, match-tiles\n"
            + "Preset: Game\n"
            + "Colour overrides: none\n"
            + "Screens off: none\n"
            + "Debug log: off\n"
            + "\n"
            + "OK: badge (Health badge)\n"
            + "not checked yet: staff-numbers (Staff numbers)\n"
            + "disabled: proof-staff-table (Staff table proof (dev)): InvalidOperationException: T7UI test throw\n"
            + "off: jadedness (Jadedness)\n",
            text);
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-01")]
    public void TextWithAnEmptyDryRunListHasNoDevLine()
    {
        SettingsReport settings = new(Preset.Game, Array.Empty<string>(), ScreenSwitches.AllOn, DebugLog: false);

        string withList = SelfCheckReport.Text("0.0.1", Build, "unknown", "2026-11-29 10:00:00", MixedRows, new HealthSummary(2, 3, BadgeLevel.Warn), settings, Array.Empty<string>());
        string without = SelfCheckReport.Text("0.0.1", Build, "unknown", "2026-11-29 10:00:00", MixedRows, new HealthSummary(2, 3, BadgeLevel.Warn), settings);

        Assert.Equal(without, withList);
        Assert.DoesNotContain("Dev:", withList, StringComparison.Ordinal);
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-01")]
    public void TheDevLineStaysOnOneLine()
    {
        SettingsReport settings = new(Preset.Game, Array.Empty<string>(), ScreenSwitches.AllOn, DebugLog: false);

        string text = SelfCheckReport.Text("0.0.1", Build, "unknown", "2026-11-29 10:00:00", Array.Empty<FeatureRow>(), new HealthSummary(0, 0, BadgeLevel.Good), settings, BrokenId);

        Assert.Contains("Dev: simulated missing anchors: staff-search fake: row\n", text, StringComparison.Ordinal);
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-01")]
    public void TextWithANullDryRunListThrows()
    {
        SettingsReport settings = new(Preset.Game, Array.Empty<string>(), ScreenSwitches.AllOn, DebugLog: false);

        _ = Assert.Throws<ArgumentNullException>(() =>
            SelfCheckReport.Text("0.0.1", Build, "unknown", "2026-11-29 10:00:00", Array.Empty<FeatureRow>(), new HealthSummary(0, 0, BadgeLevel.Good), settings, null!));
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-01")]
    public void ANewBuildWithNoReportIsWritten()
    {
        Assert.True(SelfCheckReport.ShouldWrite(null, "0.0.1", simulating: false));
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-01")]
    public void AReportOfTheSameVersionIsKept()
    {
        Assert.False(SelfCheckReport.ShouldWrite(ReportHead("0.0.1"), "0.0.1", simulating: false));
    }

    [Theory]
    [Trait("req", "REQ-HEALTH-01")]
    [InlineData("0.0.0")]
    [InlineData("0.0.10")]
    [InlineData("0.0.1 ")]
    [InlineData("v0.0.1")]
    [InlineData("")]
    public void AReportOfAnotherVersionIsWrittenAgain(string written)
    {
        Assert.True(SelfCheckReport.ShouldWrite(ReportHead(written), "0.0.1", simulating: false));
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-01")]
    public void AReportWithWindowsLineEndsStillMatches()
    {
        string head = ReportHead("0.0.1").Replace("\n", "\r\n", StringComparison.Ordinal);

        Assert.False(SelfCheckReport.ShouldWrite(head, "0.0.1", simulating: false));
    }

    [Theory]
    [Trait("req", "REQ-HEALTH-01")]
    [InlineData("")]
    [InlineData("T7UI self-check\n")]
    [InlineData("T7UI self-check\nGame: 27.1.1+2511875\n\nOK: badge (Health badge)\n")]
    [InlineData("T7UI:0.0.1\n")]
    [InlineData("\nT7UI: 0.0.1\n")]
    public void AReportWithoutAVersionLineIsWrittenAgain(string head)
    {
        Assert.True(SelfCheckReport.ShouldWrite(head, "0.0.1", simulating: false));
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-01")]
    public void OnlyTheHeaderIsRead()
    {
        // A version line below the blank line is a row, not the header.
        Assert.True(SelfCheckReport.ShouldWrite("T7UI self-check\n\nT7UI: 0.0.1\n", "0.0.1", simulating: false));

        // So is a dry-run line: the report is kept.
        Assert.False(SelfCheckReport.ShouldWrite(ReportHead("0.0.1") + "Dev: simulated missing anchors: staff-search\n", "0.0.1", simulating: false));
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-01")]
    public void AHeadCutWithoutABlankLineIsStillRead()
    {
        Assert.False(SelfCheckReport.ShouldWrite("T7UI self-check\nT7UI: 0.0.1\nGame: 27.1", "0.0.1", simulating: false));
        Assert.False(SelfCheckReport.ShouldWrite("T7UI self-check\nT7UI: 0.0.1", "0.0.1", simulating: false));
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-01")]
    public void TheFirstVersionLineCounts()
    {
        Assert.False(SelfCheckReport.ShouldWrite("T7UI: 0.0.1\nT7UI: 0.0.2\n\n", "0.0.1", simulating: false));
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-01")]
    public void AReportFromADryRunIsWrittenAgain()
    {
        string head = "T7UI self-check\nT7UI: 0.0.1\nBadge: T7UI ⚠ 4/6\nDev: simulated missing anchors: staff-search, match-tiles\nPreset: Game\n\n";

        Assert.True(SelfCheckReport.ShouldWrite(head, "0.0.1", simulating: false));
    }

    [Theory]
    [Trait("req", "REQ-HEALTH-01")]
    [InlineData(null)]
    [InlineData("0.0.1")]
    public void ADryRunAlwaysWrites(string? written)
    {
        string? head = written is null ? null : ReportHead(written);

        Assert.True(SelfCheckReport.ShouldWrite(head, "0.0.1", simulating: true));
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-01")]
    public void ShouldWriteWithANullVersionThrows()
    {
        _ = Assert.Throws<ArgumentNullException>(() => SelfCheckReport.ShouldWrite(null, null!, simulating: false));
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-01")]
    public void AWrittenReportIsKeptByTheSameVersionAndReplacedByTheNext()
    {
        SettingsReport settings = new(Preset.Game, Array.Empty<string>(), ScreenSwitches.AllOn, DebugLog: false);
        string text = SelfCheckReport.Text("0.0.1", Build, "unknown", "2026-11-29 10:00:00", MixedRows, new HealthSummary(2, 3, BadgeLevel.Warn), settings, Array.Empty<string>());

        Assert.False(SelfCheckReport.ShouldWrite(text, "0.0.1", simulating: false));
        Assert.True(SelfCheckReport.ShouldWrite(text, "0.0.2", simulating: false));
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-01")]
    public void AWrittenDryRunReportIsReplacedByTheNextSession()
    {
        SettingsReport settings = new(Preset.Game, Array.Empty<string>(), ScreenSwitches.AllOn, DebugLog: false);
        string text = SelfCheckReport.Text("0.0.1", Build, "unknown", "2026-11-29 10:00:00", MixedRows, new HealthSummary(2, 3, BadgeLevel.Warn), settings, StaffSearchAndMatchTiles);

        Assert.True(SelfCheckReport.ShouldWrite(text, "0.0.1", simulating: false));
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-01")]
    public void TextWrittenWhileAllAreSimulatedDisabledHasItsDevLineAfterTheBadge()
    {
        SettingsReport settings = new(Preset.Game, Array.Empty<string>(), ScreenSwitches.AllOn, DebugLog: false);

        string text = SelfCheckReport.Text("0.0.1", Build, "6.0.0-be.755+3fab71a", "2026-11-29 10:00:00", MixedRows, new HealthSummary(0, 3, BadgeLevel.Bad), settings, Array.Empty<string>(), simulatedAllDisabled: true);

        Assert.StartsWith(
            "T7UI self-check\n"
            + "T7UI: 0.0.1\n"
            + "Game: 27.1.1+2511875\n"
            + "Store: GamePass 0.9.2562.0\n"
            + "BepInEx: 6.0.0-be.755+3fab71a\n"
            + "Written: 2026-11-29 10:00:00\n"
            + "Badge: T7UI ✗ 0/3\n"
            + "Dev: simulated all disabled\n"
            + "Preset: Game\n",
            text,
            StringComparison.Ordinal);
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-01")]
    public void BothDevLinesComeAfterTheBadgeMissingAnchorsFirst()
    {
        SettingsReport settings = new(Preset.Game, Array.Empty<string>(), ScreenSwitches.AllOn, DebugLog: false);

        string text = SelfCheckReport.Text("0.0.1", Build, "unknown", "2026-11-29 10:00:00", MixedRows, new HealthSummary(2, 3, BadgeLevel.Warn), settings, StaffSearchAndMatchTiles, simulatedAllDisabled: true);

        Assert.Contains(
            "Badge: T7UI ⚠ 2/3\n"
            + "Dev: simulated missing anchors: staff-search, match-tiles\n"
            + "Dev: simulated all disabled\n"
            + "Preset: Game\n",
            text,
            StringComparison.Ordinal);
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-01")]
    public void TextWithoutTheSimulationHasNoAllDisabledLine()
    {
        SettingsReport settings = new(Preset.Game, Array.Empty<string>(), ScreenSwitches.AllOn, DebugLog: false);

        string withFlag = SelfCheckReport.Text("0.0.1", Build, "unknown", "2026-11-29 10:00:00", MixedRows, new HealthSummary(2, 3, BadgeLevel.Warn), settings, StaffSearchAndMatchTiles, simulatedAllDisabled: false);
        string without = SelfCheckReport.Text("0.0.1", Build, "unknown", "2026-11-29 10:00:00", MixedRows, new HealthSummary(2, 3, BadgeLevel.Warn), settings, StaffSearchAndMatchTiles);

        Assert.Equal(without, withFlag);
        Assert.DoesNotContain(SelfCheckReport.SimulatedAllLine, withFlag, StringComparison.Ordinal);
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-01")]
    public void TextWithBothSimulationsAndANullDryRunListThrows()
    {
        SettingsReport settings = new(Preset.Game, Array.Empty<string>(), ScreenSwitches.AllOn, DebugLog: false);

        _ = Assert.Throws<ArgumentNullException>(() =>
            SelfCheckReport.Text("0.0.1", Build, "unknown", "2026-11-29 10:00:00", Array.Empty<FeatureRow>(), new HealthSummary(0, 0, BadgeLevel.Good), settings, null!, simulatedAllDisabled: true));
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-01")]
    public void EveryDevLineStartsWithTheDevPrefix()
    {
        Assert.StartsWith(SelfCheckReport.DevLinePrefix, SelfCheckReport.SimulatedLinePrefix, StringComparison.Ordinal);
        Assert.StartsWith(SelfCheckReport.DevLinePrefix, SelfCheckReport.SimulatedAllLine, StringComparison.Ordinal);
        Assert.Equal("Dev: ", SelfCheckReport.DevLinePrefix);
    }

    [Theory]
    [Trait("req", "REQ-HEALTH-01")]
    [InlineData("Dev: simulated all disabled")]
    [InlineData("Dev: simulated missing anchors: jadedness")]
    [InlineData("Dev: a line a later version adds")]
    public void AReportWithAnyDevHeaderLineIsWrittenAgain(string devLine)
    {
        string head = "T7UI self-check\nT7UI: 0.0.1\nBadge: T7UI ✗ 0/6\n" + devLine + "\nPreset: Game\n\n";

        Assert.True(SelfCheckReport.ShouldWrite(head, "0.0.1", simulating: false));
        Assert.True(SelfCheckReport.ShouldWrite(head.Replace("\n", "\r\n", StringComparison.Ordinal), "0.0.1", simulating: false));
    }

    [Theory]
    [Trait("req", "REQ-HEALTH-01")]
    [InlineData("Dev:simulated all disabled")]
    [InlineData("Developer: simulated all disabled")]
    [InlineData(" Dev: simulated all disabled")]
    [InlineData("dev: simulated all disabled")]
    public void ALineThatOnlyLooksLikeADevLineKeepsTheReport(string line)
    {
        string head = "T7UI self-check\nT7UI: 0.0.1\n" + line + "\n\n";

        Assert.False(SelfCheckReport.ShouldWrite(head, "0.0.1", simulating: false));
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-01")]
    public void AnAllDisabledLineBelowTheHeaderKeepsTheReport()
    {
        Assert.False(SelfCheckReport.ShouldWrite(ReportHead("0.0.1") + SelfCheckReport.SimulatedAllLine + "\n", "0.0.1", simulating: false));
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-01")]
    public void AReportWrittenWhileAllAreSimulatedDisabledIsReplacedByTheNextSession()
    {
        SettingsReport settings = new(Preset.Game, Array.Empty<string>(), ScreenSwitches.AllOn, DebugLog: false);
        string text = SelfCheckReport.Text("0.0.1", Build, "unknown", "2026-11-29 10:00:00", MixedRows, new HealthSummary(0, 3, BadgeLevel.Bad), settings, Array.Empty<string>(), simulatedAllDisabled: true);

        Assert.True(SelfCheckReport.ShouldWrite(text, "0.0.1", simulating: false));
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-01")]
    public void AReportWrittenWithNoSimulationIsKeptByTheNextSession()
    {
        SettingsReport settings = new(Preset.Game, Array.Empty<string>(), ScreenSwitches.AllOn, DebugLog: false);
        string text = SelfCheckReport.Text("0.0.1", Build, "unknown", "2026-11-29 10:00:00", MixedRows, new HealthSummary(2, 3, BadgeLevel.Warn), settings, Array.Empty<string>(), simulatedAllDisabled: false);

        Assert.False(SelfCheckReport.ShouldWrite(text, "0.0.1", simulating: false));
    }

    // The header of a report as the writer makes it, ending with the blank line.
    private static string ReportHead(string version)
    {
        return "T7UI self-check\nT7UI: " + version + "\nGame: 27.1.1+2511875\nStore: GamePass 0.9.2562.0\nBadge: T7UI ✓ 6/6\nPreset: Game\n\nOK: badge (Health badge)\n";
    }
}
