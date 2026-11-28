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
            Preset.ColourBlindSafe,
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
            + "Preset: ColourBlindSafe\n"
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
}
