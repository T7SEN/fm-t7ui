// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core;
using T7UI.Core.Health;
using T7UI.Core.Settings;

using Xunit;

namespace T7UI.Core.Tests.Health;

public sealed class SelfCheckReportTests
{
    // The BepInEx build these tests run on, and the one before it.
    private const string Be793 = "6.0.0-be.793+dbc82f0";
    private const string Be755 = "6.0.0-be.755+3fab71a";

    // The header lines that name the session, as the writer makes them, for T7UI 0.0.1 on
    // Build and Be793.
    private const string SessionLines = "T7UI self-check\nT7UI: 0.0.1\nGame: 27.1.1+2511875\nStore: GamePass 0.9.2562.0\nBepInEx: " + Be793 + "\n";

    private static readonly BuildId Build = BuildId.Create("27.1.1+2511875", "0.9.2562.0");
    private static readonly string[] ConditionAndJadedness = { "Condition", "Jadedness" };
    private static readonly string[] BrokenName = { "Condition\nfake: row" };
    private static readonly string[] MergedAndMatchTiles = { "merged-technicals", "match-tiles" };
    private static readonly string[] BrokenId = { "merged-technicals\nfake: row" };

    private static readonly FeatureRow[] MixedRows =
    {
        new(new FeatureInfo("badge", "Health badge", IsDev: false), new FeatureHealth(HealthKind.Ok, string.Empty)),
        new(new FeatureInfo("squad-condition", "Squad condition", IsDev: false), new FeatureHealth(HealthKind.Unverified, string.Empty)),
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
            + "not checked yet: squad-condition (Squad condition)\n"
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
            ConditionAndJadedness,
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
            + "Colour overrides: Condition, Jadedness\n"
            + "Screens off: PlayerTooltip\n"
            + "Debug log: on\n"
            + "\n"
            + "OK: badge (Health badge)\n"
            + "not checked yet: squad-condition (Squad condition)\n"
            + "disabled: proof-staff-table (Staff table proof (dev)): InvalidOperationException: T7UI test throw\n"
            + "off: jadedness (Jadedness)\n",
            text);
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-01")]
    public void TextWithDefaultSettingsSaysNoneAndOff()
    {
        SettingsReport settings = new(Array.Empty<string>(), ScreenSwitches.AllOn, DebugLog: false);

        string text = SelfCheckReport.Text("0.0.1", Build, "unknown", "2026-11-28 10:00:00", Array.Empty<FeatureRow>(), new HealthSummary(0, 0, BadgeLevel.Good), settings);

        Assert.EndsWith(
            "Badge: T7UI ✓ 0/0\n"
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
        SettingsReport settings = new(BrokenName, ScreenSwitches.AllOn, DebugLog: false);

        string text = SelfCheckReport.Text("0.0.1", Build, "unknown", "2026-11-28 10:00:00", Array.Empty<FeatureRow>(), new HealthSummary(0, 0, BadgeLevel.Good), settings);

        Assert.Contains("Colour overrides: Condition fake: row\n", text, StringComparison.Ordinal);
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
        SettingsReport settings = new(Array.Empty<string>(), ScreenSwitches.AllOn, DebugLog: false);

        string text = SelfCheckReport.Text("0.0.1", Build, "6.0.0-be.755+3fab71a", "2026-11-29 10:00:00", MixedRows, new HealthSummary(2, 3, BadgeLevel.Warn), settings, MergedAndMatchTiles);

        Assert.Equal(
            "T7UI self-check\n"
            + "T7UI: 0.0.1\n"
            + "Game: 27.1.1+2511875\n"
            + "Store: GamePass 0.9.2562.0\n"
            + "BepInEx: 6.0.0-be.755+3fab71a\n"
            + "Written: 2026-11-29 10:00:00\n"
            + "Badge: T7UI ⚠ 2/3\n"
            + "Dev: simulated missing anchors: merged-technicals, match-tiles\n"
            + "Colour overrides: none\n"
            + "Screens off: none\n"
            + "Debug log: off\n"
            + "\n"
            + "OK: badge (Health badge)\n"
            + "not checked yet: squad-condition (Squad condition)\n"
            + "disabled: proof-staff-table (Staff table proof (dev)): InvalidOperationException: T7UI test throw\n"
            + "off: jadedness (Jadedness)\n",
            text);
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-01")]
    public void TextWithAnEmptyDryRunListHasNoDevLine()
    {
        SettingsReport settings = new(Array.Empty<string>(), ScreenSwitches.AllOn, DebugLog: false);

        string withList = SelfCheckReport.Text("0.0.1", Build, "unknown", "2026-11-29 10:00:00", MixedRows, new HealthSummary(2, 3, BadgeLevel.Warn), settings, Array.Empty<string>());
        string without = SelfCheckReport.Text("0.0.1", Build, "unknown", "2026-11-29 10:00:00", MixedRows, new HealthSummary(2, 3, BadgeLevel.Warn), settings);

        Assert.Equal(without, withList);
        Assert.DoesNotContain("Dev:", withList, StringComparison.Ordinal);
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-01")]
    public void TheDevLineStaysOnOneLine()
    {
        SettingsReport settings = new(Array.Empty<string>(), ScreenSwitches.AllOn, DebugLog: false);

        string text = SelfCheckReport.Text("0.0.1", Build, "unknown", "2026-11-29 10:00:00", Array.Empty<FeatureRow>(), new HealthSummary(0, 0, BadgeLevel.Good), settings, BrokenId);

        Assert.Contains("Dev: simulated missing anchors: merged-technicals fake: row\n", text, StringComparison.Ordinal);
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-01")]
    public void TextWithANullDryRunListThrows()
    {
        SettingsReport settings = new(Array.Empty<string>(), ScreenSwitches.AllOn, DebugLog: false);

        _ = Assert.Throws<ArgumentNullException>(() =>
            SelfCheckReport.Text("0.0.1", Build, "unknown", "2026-11-29 10:00:00", Array.Empty<FeatureRow>(), new HealthSummary(0, 0, BadgeLevel.Good), settings, null!));
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-01")]
    public void ANewBuildWithNoReportIsWritten()
    {
        Assert.True(SelfCheckReport.ShouldWrite(null, "0.0.1", Build, Be793, simulating: false));
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-01")]
    public void AReportOfTheSameVersionIsKept()
    {
        Assert.False(SelfCheckReport.ShouldWrite(ReportHead("0.0.1"), "0.0.1", Build, Be793, simulating: false));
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
        Assert.True(SelfCheckReport.ShouldWrite(ReportHead(written), "0.0.1", Build, Be793, simulating: false));
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-01")]
    public void AReportWithWindowsLineEndsStillMatches()
    {
        string head = ReportHead("0.0.1").Replace("\n", "\r\n", StringComparison.Ordinal);

        Assert.False(SelfCheckReport.ShouldWrite(head, "0.0.1", Build, Be793, simulating: false));
    }

    [Theory]
    [Trait("req", "REQ-HEALTH-01")]
    [InlineData("")]
    [InlineData("T7UI self-check\n")]
    [InlineData("T7UI self-check\nGame: 27.1.1+2511875\nStore: GamePass 0.9.2562.0\nBepInEx: 6.0.0-be.793+dbc82f0\n\nOK: badge (Health badge)\n")]
    [InlineData("T7UI self-check\nT7UI:0.0.1\nGame: 27.1.1+2511875\nStore: GamePass 0.9.2562.0\nBepInEx: 6.0.0-be.793+dbc82f0\n\n")]
    [InlineData("\nT7UI: 0.0.1\nGame: 27.1.1+2511875\nStore: GamePass 0.9.2562.0\nBepInEx: 6.0.0-be.793+dbc82f0\n\n")]
    public void AReportWithoutAVersionLineIsWrittenAgain(string head)
    {
        Assert.True(SelfCheckReport.ShouldWrite(head, "0.0.1", Build, Be793, simulating: false));
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-01")]
    public void OnlyTheHeaderIsRead()
    {
        // A version line below the blank line is a row, not the header.
        Assert.True(SelfCheckReport.ShouldWrite(
            "T7UI self-check\nGame: 27.1.1+2511875\nStore: GamePass 0.9.2562.0\nBepInEx: 6.0.0-be.793+dbc82f0\n\nT7UI: 0.0.1\n", "0.0.1", Build, Be793, simulating: false));

        // So is a dry-run line: the report is kept.
        Assert.False(SelfCheckReport.ShouldWrite(ReportHead("0.0.1") + "Dev: simulated missing anchors: merged-technicals\n", "0.0.1", Build, Be793, simulating: false));
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-01")]
    public void AHeadCutWithoutABlankLineIsStillRead()
    {
        Assert.False(SelfCheckReport.ShouldWrite(SessionLines + "Written: 2026-11", "0.0.1", Build, Be793, simulating: false));
        Assert.False(SelfCheckReport.ShouldWrite(SessionLines.TrimEnd('\n'), "0.0.1", Build, Be793, simulating: false));
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-01")]
    public void TheFirstVersionLineCounts()
    {
        string head = SessionLines.Replace("T7UI: 0.0.1\n", "T7UI: 0.0.1\nT7UI: 0.0.2\n", StringComparison.Ordinal) + "\n";

        Assert.False(SelfCheckReport.ShouldWrite(head, "0.0.1", Build, Be793, simulating: false));
    }

    [Theory]
    [Trait("req", "REQ-HEALTH-01")]
    [InlineData(Be755)]
    [InlineData("6.0.0-be.793")]
    [InlineData("6.0.0-be.793+dbc82f1")]
    [InlineData("6.0.0-be.793+dbc82f0 ")]
    [InlineData("6.0.0-be.793+DBC82F0")]
    [InlineData("unknown")]
    [InlineData("")]
    public void AReportFromAnotherBepInExBuildIsWrittenAgain(string written)
    {
        string head = ReportHead("0.0.1").Replace("BepInEx: " + Be793, "BepInEx: " + written, StringComparison.Ordinal);

        Assert.True(SelfCheckReport.ShouldWrite(head, "0.0.1", Build, Be793, simulating: false));
        Assert.True(SelfCheckReport.ShouldWrite(head.Replace("\n", "\r\n", StringComparison.Ordinal), "0.0.1", Build, Be793, simulating: false));
    }

    [Theory]
    [Trait("req", "REQ-HEALTH-01")]
    [InlineData("GamePass 0.9.2570.0")]
    [InlineData("GamePass unknown")]
    [InlineData("gamepass 0.9.2562.0")]
    [InlineData("Steam/Epic")]
    [InlineData("")]
    public void AReportFromAnotherStoreBuildIsWrittenAgain(string written)
    {
        string head = ReportHead("0.0.1").Replace("Store: GamePass 0.9.2562.0", "Store: " + written, StringComparison.Ordinal);

        Assert.True(SelfCheckReport.ShouldWrite(head, "0.0.1", Build, Be793, simulating: false));
    }

    [Theory]
    [Trait("req", "REQ-HEALTH-01")]
    [InlineData("27.1.1-2511875")]
    [InlineData("27.1.2+2520000")]
    [InlineData("unknown")]
    [InlineData("")]
    public void AReportFromAnotherGameBuildIsWrittenAgain(string written)
    {
        // "27.1.1-2511875" has the same file name as the running build, so only the line tells them apart.
        string head = ReportHead("0.0.1").Replace("Game: 27.1.1+2511875", "Game: " + written, StringComparison.Ordinal);

        Assert.True(SelfCheckReport.ShouldWrite(head, "0.0.1", Build, Be793, simulating: false));
    }

    [Theory]
    [Trait("req", "REQ-HEALTH-01")]
    [InlineData("Game: 27.1.1+2511875\n")]
    [InlineData("Store: GamePass 0.9.2562.0\n")]
    [InlineData("BepInEx: 6.0.0-be.793+dbc82f0\n")]
    public void AReportWithoutAGameStoreOrBepInExLineIsWrittenAgain(string missing)
    {
        string head = ReportHead("0.0.1").Replace(missing, string.Empty, StringComparison.Ordinal);

        Assert.True(SelfCheckReport.ShouldWrite(head, "0.0.1", Build, Be793, simulating: false));
    }

    [Theory]
    [Trait("req", "REQ-HEALTH-01")]
    [InlineData("BepInEx:6.0.0-be.793+dbc82f0")]
    [InlineData("bepinex: 6.0.0-be.793+dbc82f0")]
    [InlineData(" BepInEx: 6.0.0-be.793+dbc82f0")]
    [InlineData("BepInEx 6.0.0-be.793+dbc82f0")]
    public void ALineThatOnlyLooksLikeTheBepInExLineDoesNotCount(string line)
    {
        string head = ReportHead("0.0.1").Replace("BepInEx: " + Be793, line, StringComparison.Ordinal);

        Assert.True(SelfCheckReport.ShouldWrite(head, "0.0.1", Build, Be793, simulating: false));
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-01")]
    public void ABepInExLineBelowTheHeaderDoesNotCount()
    {
        string head = ReportHead("0.0.1").Replace("BepInEx: " + Be793 + "\n", string.Empty, StringComparison.Ordinal) + "BepInEx: " + Be793 + "\n";

        Assert.True(SelfCheckReport.ShouldWrite(head, "0.0.1", Build, Be793, simulating: false));
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-01")]
    public void TheFirstBepInExLineCounts()
    {
        string keep = ReportHead("0.0.1").Replace("BepInEx: " + Be793 + "\n", "BepInEx: " + Be793 + "\nBepInEx: " + Be755 + "\n", StringComparison.Ordinal);
        string write = ReportHead("0.0.1").Replace("BepInEx: " + Be793 + "\n", "BepInEx: " + Be755 + "\nBepInEx: " + Be793 + "\n", StringComparison.Ordinal);

        Assert.False(SelfCheckReport.ShouldWrite(keep, "0.0.1", Build, Be793, simulating: false));
        Assert.True(SelfCheckReport.ShouldWrite(write, "0.0.1", Build, Be793, simulating: false));
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-01")]
    public void AReportWrittenOnBe755IsReplacedOnBe793AndThenKept()
    {
        SettingsReport settings = new(Array.Empty<string>(), ScreenSwitches.AllOn, DebugLog: false);
        string old = SelfCheckReport.Text("0.0.1", Build, Be755, "2026-11-29 02:04:04", MixedRows, new HealthSummary(2, 3, BadgeLevel.Warn), settings, Array.Empty<string>());
        string fresh = SelfCheckReport.Text("0.0.1", Build, Be793, "2026-11-29 12:00:00", MixedRows, new HealthSummary(2, 3, BadgeLevel.Warn), settings, Array.Empty<string>());

        Assert.True(SelfCheckReport.ShouldWrite(old, "0.0.1", Build, Be793, simulating: false));
        Assert.False(SelfCheckReport.ShouldWrite(fresh, "0.0.1", Build, Be793, simulating: false));
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-01")]
    public void AReportWithUnreadBuildsIsKeptOnlyWhileTheyStayUnread()
    {
        BuildId unread = BuildId.Create(null, null);
        SettingsReport settings = new(Array.Empty<string>(), ScreenSwitches.AllOn, DebugLog: false);
        string text = SelfCheckReport.Text("0.0.1", unread, BuildId.Unknown, "2026-11-29 10:00:00", MixedRows, new HealthSummary(2, 3, BadgeLevel.Warn), settings, Array.Empty<string>());

        Assert.False(SelfCheckReport.ShouldWrite(text, "0.0.1", unread, BuildId.Unknown, simulating: false));
        Assert.True(SelfCheckReport.ShouldWrite(text, "0.0.1", Build, BuildId.Unknown, simulating: false));
        Assert.True(SelfCheckReport.ShouldWrite(text, "0.0.1", unread, Be793, simulating: false));
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-01")]
    public void AReportFromADryRunIsWrittenAgain()
    {
        string head = SessionLines + "Badge: T7UI ⚠ 4/6\nDev: simulated missing anchors: merged-technicals, match-tiles\n\n";

        Assert.True(SelfCheckReport.ShouldWrite(head, "0.0.1", Build, Be793, simulating: false));
    }

    [Theory]
    [Trait("req", "REQ-HEALTH-01")]
    [InlineData(null)]
    [InlineData("0.0.1")]
    public void ADryRunAlwaysWrites(string? written)
    {
        string? head = written is null ? null : ReportHead(written);

        Assert.True(SelfCheckReport.ShouldWrite(head, "0.0.1", Build, Be793, simulating: true));
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-01")]
    public void ShouldWriteWithANullVersionThrows()
    {
        _ = Assert.Throws<ArgumentNullException>(() => SelfCheckReport.ShouldWrite(null, null!, Build, Be793, simulating: false));
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-01")]
    public void ShouldWriteWithANullBuildThrows()
    {
        _ = Assert.Throws<ArgumentNullException>(() => SelfCheckReport.ShouldWrite(null, "0.0.1", null!, Be793, simulating: false));
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-01")]
    public void ShouldWriteWithANullBepInExVersionThrows()
    {
        _ = Assert.Throws<ArgumentNullException>(() => SelfCheckReport.ShouldWrite(null, "0.0.1", Build, null!, simulating: false));
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-01")]
    public void AWrittenReportIsKeptByTheSameVersionAndReplacedByTheNext()
    {
        SettingsReport settings = new(Array.Empty<string>(), ScreenSwitches.AllOn, DebugLog: false);
        string text = SelfCheckReport.Text("0.0.1", Build, "unknown", "2026-11-29 10:00:00", MixedRows, new HealthSummary(2, 3, BadgeLevel.Warn), settings, Array.Empty<string>());

        Assert.False(SelfCheckReport.ShouldWrite(text, "0.0.1", Build, "unknown", simulating: false));
        Assert.True(SelfCheckReport.ShouldWrite(text, "0.0.2", Build, "unknown", simulating: false));
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-01")]
    public void AWrittenDryRunReportIsReplacedByTheNextSession()
    {
        SettingsReport settings = new(Array.Empty<string>(), ScreenSwitches.AllOn, DebugLog: false);
        string text = SelfCheckReport.Text("0.0.1", Build, "unknown", "2026-11-29 10:00:00", MixedRows, new HealthSummary(2, 3, BadgeLevel.Warn), settings, MergedAndMatchTiles);

        Assert.True(SelfCheckReport.ShouldWrite(text, "0.0.1", Build, "unknown", simulating: false));
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-01")]
    public void TextWrittenWhileAllAreSimulatedDisabledHasItsDevLineAfterTheBadge()
    {
        SettingsReport settings = new(Array.Empty<string>(), ScreenSwitches.AllOn, DebugLog: false);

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
            + "Colour overrides: none\n",
            text,
            StringComparison.Ordinal);
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-01")]
    public void BothDevLinesComeAfterTheBadgeMissingAnchorsFirst()
    {
        SettingsReport settings = new(Array.Empty<string>(), ScreenSwitches.AllOn, DebugLog: false);

        string text = SelfCheckReport.Text("0.0.1", Build, "unknown", "2026-11-29 10:00:00", MixedRows, new HealthSummary(2, 3, BadgeLevel.Warn), settings, MergedAndMatchTiles, simulatedAllDisabled: true);

        Assert.Contains(
            "Badge: T7UI ⚠ 2/3\n"
            + "Dev: simulated missing anchors: merged-technicals, match-tiles\n"
            + "Dev: simulated all disabled\n"
            + "Colour overrides: none\n",
            text,
            StringComparison.Ordinal);
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-01")]
    public void TextWithoutTheSimulationHasNoAllDisabledLine()
    {
        SettingsReport settings = new(Array.Empty<string>(), ScreenSwitches.AllOn, DebugLog: false);

        string withFlag = SelfCheckReport.Text("0.0.1", Build, "unknown", "2026-11-29 10:00:00", MixedRows, new HealthSummary(2, 3, BadgeLevel.Warn), settings, MergedAndMatchTiles, simulatedAllDisabled: false);
        string without = SelfCheckReport.Text("0.0.1", Build, "unknown", "2026-11-29 10:00:00", MixedRows, new HealthSummary(2, 3, BadgeLevel.Warn), settings, MergedAndMatchTiles);

        Assert.Equal(without, withFlag);
        Assert.DoesNotContain(SelfCheckReport.SimulatedAllLine, withFlag, StringComparison.Ordinal);
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-01")]
    public void TextWithBothSimulationsAndANullDryRunListThrows()
    {
        SettingsReport settings = new(Array.Empty<string>(), ScreenSwitches.AllOn, DebugLog: false);

        _ = Assert.Throws<ArgumentNullException>(() =>
            SelfCheckReport.Text("0.0.1", Build, "unknown", "2026-11-29 10:00:00", Array.Empty<FeatureRow>(), new HealthSummary(0, 0, BadgeLevel.Good), settings, null!, simulatedAllDisabled: true));
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-01")]
    public void EveryDevLineStartsWithTheDevPrefix()
    {
        Assert.StartsWith(SelfCheckReport.DevLinePrefix, SelfCheckReport.SimulatedLinePrefix, StringComparison.Ordinal);
        Assert.StartsWith(SelfCheckReport.DevLinePrefix, SelfCheckReport.SimulatedAllLine, StringComparison.Ordinal);
        Assert.StartsWith(SelfCheckReport.DevLinePrefix, SelfCheckReport.ForcedErrorsLine, StringComparison.Ordinal);
        Assert.Equal("Dev: ", SelfCheckReport.DevLinePrefix);
    }

    [Theory]
    [Trait("req", "REQ-HEALTH-01")]
    [InlineData("Dev: simulated all disabled")]
    [InlineData("Dev: simulated missing anchors: jadedness")]
    [InlineData("Dev: forced errors")]
    [InlineData("Dev: a line a later version adds")]
    public void AReportWithAnyDevHeaderLineIsWrittenAgain(string devLine)
    {
        string head = SessionLines + "Badge: T7UI ✗ 0/6\n" + devLine + "\n\n";

        Assert.True(SelfCheckReport.ShouldWrite(head, "0.0.1", Build, Be793, simulating: false));
        Assert.True(SelfCheckReport.ShouldWrite(head.Replace("\n", "\r\n", StringComparison.Ordinal), "0.0.1", Build, Be793, simulating: false));
    }

    [Theory]
    [Trait("req", "REQ-HEALTH-01")]
    [InlineData("Dev:simulated all disabled")]
    [InlineData("Developer: simulated all disabled")]
    [InlineData(" Dev: simulated all disabled")]
    [InlineData("dev: simulated all disabled")]
    public void ALineThatOnlyLooksLikeADevLineKeepsTheReport(string line)
    {
        string head = SessionLines + line + "\n\n";

        Assert.False(SelfCheckReport.ShouldWrite(head, "0.0.1", Build, Be793, simulating: false));
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-01")]
    public void AnAllDisabledLineBelowTheHeaderKeepsTheReport()
    {
        Assert.False(SelfCheckReport.ShouldWrite(ReportHead("0.0.1") + SelfCheckReport.SimulatedAllLine + "\n", "0.0.1", Build, Be793, simulating: false));
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-01")]
    public void AReportWrittenWhileAllAreSimulatedDisabledIsReplacedByTheNextSession()
    {
        SettingsReport settings = new(Array.Empty<string>(), ScreenSwitches.AllOn, DebugLog: false);
        string text = SelfCheckReport.Text("0.0.1", Build, "unknown", "2026-11-29 10:00:00", MixedRows, new HealthSummary(0, 3, BadgeLevel.Bad), settings, Array.Empty<string>(), simulatedAllDisabled: true);

        Assert.True(SelfCheckReport.ShouldWrite(text, "0.0.1", Build, "unknown", simulating: false));
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-01")]
    public void AReportWrittenWithNoSimulationIsKeptByTheNextSession()
    {
        SettingsReport settings = new(Array.Empty<string>(), ScreenSwitches.AllOn, DebugLog: false);
        string text = SelfCheckReport.Text("0.0.1", Build, "unknown", "2026-11-29 10:00:00", MixedRows, new HealthSummary(2, 3, BadgeLevel.Warn), settings, Array.Empty<string>(), simulatedAllDisabled: false);

        Assert.False(SelfCheckReport.ShouldWrite(text, "0.0.1", Build, "unknown", simulating: false));
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-01")]
    public void TextAfterAForcedErrorHasItsDevLineAfterTheBadge()
    {
        SettingsReport settings = new(Array.Empty<string>(), ScreenSwitches.AllOn, DebugLog: false);

        string text = SelfCheckReport.Text("0.0.1", Build, Be793, "2026-12-09 21:40:00", MixedRows, new HealthSummary(1, 4, BadgeLevel.Warn), settings, Array.Empty<string>(), simulatedAllDisabled: false, forcedErrors: true);

        Assert.StartsWith(
            "T7UI self-check\n"
            + "T7UI: 0.0.1\n"
            + "Game: 27.1.1+2511875\n"
            + "Store: GamePass 0.9.2562.0\n"
            + "BepInEx: " + Be793 + "\n"
            + "Written: 2026-12-09 21:40:00\n"
            + "Badge: T7UI ⚠ 1/4\n"
            + "Dev: forced errors\n"
            + "Colour overrides: none\n",
            text,
            StringComparison.Ordinal);
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-01")]
    public void TheForcedErrorsLineComesAfterTheSimulationLines()
    {
        SettingsReport settings = new(Array.Empty<string>(), ScreenSwitches.AllOn, DebugLog: false);

        string text = SelfCheckReport.Text("0.0.1", Build, "unknown", "2026-12-09 10:00:00", MixedRows, new HealthSummary(2, 3, BadgeLevel.Warn), settings, MergedAndMatchTiles, simulatedAllDisabled: true, forcedErrors: true);

        Assert.Contains(
            "Badge: T7UI ⚠ 2/3\n"
            + "Dev: simulated missing anchors: merged-technicals, match-tiles\n"
            + "Dev: simulated all disabled\n"
            + "Dev: forced errors\n"
            + "Colour overrides: none\n",
            text,
            StringComparison.Ordinal);
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-01")]
    public void TextWithoutAForcedErrorHasNoForcedErrorsLine()
    {
        SettingsReport settings = new(Array.Empty<string>(), ScreenSwitches.AllOn, DebugLog: false);

        string withFlag = SelfCheckReport.Text("0.0.1", Build, "unknown", "2026-12-09 10:00:00", MixedRows, new HealthSummary(2, 3, BadgeLevel.Warn), settings, MergedAndMatchTiles, simulatedAllDisabled: true, forcedErrors: false);
        string without = SelfCheckReport.Text("0.0.1", Build, "unknown", "2026-12-09 10:00:00", MixedRows, new HealthSummary(2, 3, BadgeLevel.Warn), settings, MergedAndMatchTiles, simulatedAllDisabled: true);

        Assert.Equal(without, withFlag);
        Assert.DoesNotContain(SelfCheckReport.ForcedErrorsLine, withFlag, StringComparison.Ordinal);
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-01")]
    public void TextAfterAForcedErrorWithANullDryRunListThrows()
    {
        SettingsReport settings = new(Array.Empty<string>(), ScreenSwitches.AllOn, DebugLog: false);

        _ = Assert.Throws<ArgumentNullException>(() =>
            SelfCheckReport.Text("0.0.1", Build, "unknown", "2026-12-09 10:00:00", Array.Empty<FeatureRow>(), new HealthSummary(0, 0, BadgeLevel.Good), settings, null!, simulatedAllDisabled: false, forcedErrors: true));
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-01")]
    public void TextAfterAForcedErrorWithNullSettingsThrows()
    {
        _ = Assert.Throws<ArgumentNullException>(() =>
            SelfCheckReport.Text("0.0.1", Build, "unknown", "2026-12-09 10:00:00", Array.Empty<FeatureRow>(), new HealthSummary(0, 0, BadgeLevel.Good), null!, Array.Empty<string>(), simulatedAllDisabled: false, forcedErrors: true));
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-01")]
    public void AReportWrittenAfterAForcedErrorIsReplacedByTheNextNormalStart()
    {
        // Both reports name the same T7UI version, game build, store build and BepInEx build.
        // Before D-078 the next start kept the first one and listed the features the test
        // switched off as disabled.
        SettingsReport settings = new(Array.Empty<string>(), ScreenSwitches.AllOn, DebugLog: false);
        string forced = SelfCheckReport.Text("0.0.1", Build, Be793, "2026-12-09 21:40:00", MixedRows, new HealthSummary(1, 4, BadgeLevel.Warn), settings, Array.Empty<string>(), simulatedAllDisabled: false, forcedErrors: true);
        string normal = SelfCheckReport.Text("0.0.1", Build, Be793, "2026-12-09 21:52:00", MixedRows, new HealthSummary(4, 4, BadgeLevel.Good), settings, Array.Empty<string>(), simulatedAllDisabled: false, forcedErrors: false);

        Assert.True(SelfCheckReport.ShouldWrite(forced, "0.0.1", Build, Be793, simulating: false));
        Assert.True(SelfCheckReport.ShouldWrite(forced.Replace("\n", "\r\n", StringComparison.Ordinal), "0.0.1", Build, Be793, simulating: false));
        Assert.False(SelfCheckReport.ShouldWrite(normal, "0.0.1", Build, Be793, simulating: false));
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-01")]
    public void AForcedErrorsLineBelowTheHeaderKeepsTheReport()
    {
        Assert.False(SelfCheckReport.ShouldWrite(ReportHead("0.0.1") + SelfCheckReport.ForcedErrorsLine + "\n", "0.0.1", Build, Be793, simulating: false));
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-01")]
    public void TheHeaderPrefixesAreTheLinesTheReportWrites()
    {
        string text = SelfCheckReport.Text("0.0.1", Build, Be793, "2026-11-29 10:00:00", MixedRows, new HealthSummary(2, 3, BadgeLevel.Warn));

        Assert.Contains("\n" + SelfCheckReport.VersionLinePrefix + "0.0.1\n", text, StringComparison.Ordinal);
        Assert.Contains("\n" + SelfCheckReport.GameLinePrefix + Build.Product + "\n", text, StringComparison.Ordinal);
        Assert.Contains("\n" + SelfCheckReport.StoreLinePrefix + Build.Store + "\n", text, StringComparison.Ordinal);
        Assert.Contains("\n" + SelfCheckReport.BepInExLinePrefix + Be793 + "\n", text, StringComparison.Ordinal);
    }

    // The header of a report as the writer makes it, ending with the blank line and one row.
    private static string ReportHead(string version)
    {
        return "T7UI self-check\nT7UI: " + version + "\nGame: 27.1.1+2511875\nStore: GamePass 0.9.2562.0\nBepInEx: " + Be793 + "\nWritten: 2026-11-29 10:00:00\nBadge: T7UI ✓ 6/6\n\nOK: badge (Health badge)\n";
    }
}
