// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core;
using T7UI.Core.Health;

using Xunit;

namespace T7UI.Core.Tests.Health;

public sealed class HealthTextTests
{
    private static readonly FeatureInfo Badge = new("badge", "Health badge", IsDev: false);
    private static readonly FeatureInfo Proof = new("proof-staff-table", "Staff table proof", IsDev: true);

    [Theory]
    [Trait("req", "REQ-HEALTH-07")]
    [InlineData(BadgeLevel.Good, "\u2713")]
    [InlineData(BadgeLevel.Warn, "\u26A0")]
    [InlineData(BadgeLevel.Bad, "\u2717")]
    public void EachLevelHasItsOwnIcon(BadgeLevel level, string icon)
    {
        Assert.Equal(icon, HealthText.Icon(level));
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-02")]
    public void CountIsWorkingOverSwitchedOn()
    {
        Assert.Equal("8/9", HealthText.Count(new HealthSummary(8, 9, BadgeLevel.Warn)));
        Assert.Equal("0/0", HealthText.Count(new HealthSummary(0, 0, BadgeLevel.Good)));
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-02")]
    public void BadgeTextNamesTheProductIconAndCount()
    {
        Assert.Equal("T7UI ✓ 9/9", HealthText.Badge(new HealthSummary(9, 9, BadgeLevel.Good)));
        Assert.Equal("T7UI ⚠ 8/9", HealthText.Badge(new HealthSummary(8, 9, BadgeLevel.Warn)));
        Assert.Equal("T7UI ✗ 0/9", HealthText.Badge(new HealthSummary(0, 9, BadgeLevel.Bad)));
    }

    [Theory]
    [Trait("req", "REQ-HEALTH-07")]
    [InlineData(HealthKind.Ok, "\u2713")]
    [InlineData(HealthKind.Disabled, "\u2717")]
    [InlineData(HealthKind.Unverified, "?")]
    [InlineData(HealthKind.Off, "\u25CB")]
    public void EachStateHasItsOwnRowIcon(HealthKind kind, string icon)
    {
        Assert.Equal(icon, HealthText.KindIcon(kind));
    }

    [Theory]
    [Trait("req", "REQ-HEALTH-07")]
    [InlineData(HealthKind.Ok, "OK")]
    [InlineData(HealthKind.Unverified, "not checked yet")]
    [InlineData(HealthKind.Off, "off")]
    [InlineData(HealthKind.Disabled, "disabled")]
    public void EachStateHasItsOwnWord(HealthKind kind, string word)
    {
        Assert.Equal(word, HealthText.KindWord(kind));
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-05")]
    public void OkRowShowsIconNameAndWord()
    {
        FeatureRow row = new(Badge, new FeatureHealth(HealthKind.Ok, string.Empty));

        Assert.Equal("✓ Health badge: OK", HealthText.Row(row));
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-05")]
    public void DisabledDevRowShowsTheDevMarkAndTheReason()
    {
        FeatureRow row = new(Proof, new FeatureHealth(HealthKind.Disabled, "InvalidOperationException: T7UI test throw"));

        Assert.Equal(
            "✗ Staff table proof (dev): disabled: InvalidOperationException: T7UI test throw",
            HealthText.Row(row));
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-05")]
    public void NotCheckedAndOffRowsShowNoReason()
    {
        FeatureRow unverified = new(Badge, new FeatureHealth(HealthKind.Unverified, string.Empty));
        FeatureRow off = new(Badge, new FeatureHealth(HealthKind.Off, string.Empty));

        Assert.Equal("? Health badge: not checked yet", HealthText.Row(unverified));
        Assert.Equal("\u25CB Health badge: off", HealthText.Row(off));
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-05")]
    public void RowTextIsTheRowWithoutItsIcon()
    {
        FeatureRow ok = new(Badge, new FeatureHealth(HealthKind.Ok, string.Empty));
        FeatureRow disabled = new(Proof, new FeatureHealth(HealthKind.Disabled, "InvalidOperationException: T7UI test throw"));

        Assert.Equal("Health badge: OK", HealthText.RowText(ok));
        Assert.Equal("Staff table proof (dev): disabled: InvalidOperationException: T7UI test throw", HealthText.RowText(disabled));
        Assert.Equal(HealthText.KindIcon(HealthKind.Ok) + " " + HealthText.RowText(ok), HealthText.Row(ok));
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-05")]
    public void DisabledRowWithoutAReasonEndsAtTheWord()
    {
        FeatureRow row = new(Badge, new FeatureHealth(HealthKind.Disabled, string.Empty));

        Assert.Equal("✗ Health badge: disabled", HealthText.Row(row));
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-05")]
    public void ShortVersionKeepsSevenCharactersOfTheHash()
    {
        Assert.Equal("6.0.0-be.755+3fab71a", HealthText.ShortVersion("6.0.0-be.755+3fab71a1914132a1d7c1b2a3"));
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-05")]
    public void ShortVersionKeepsShortValues()
    {
        Assert.Equal("6.0.0-be.755+3fab71a", HealthText.ShortVersion("6.0.0-be.755+3fab71a"));
        Assert.Equal("1.0+abc", HealthText.ShortVersion("1.0+abc"));
        Assert.Equal("0.0.1", HealthText.ShortVersion("0.0.1"));
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-05")]
    public void ShortVersionTrimsSpaces()
    {
        Assert.Equal("6.0.0-be.755+3fab71a", HealthText.ShortVersion("  6.0.0-be.755+3fab71a1914132a1  "));
    }

    [Theory]
    [Trait("req", "REQ-HEALTH-05")]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void ShortVersionOfNothingIsUnknown(string? version)
    {
        Assert.Equal("unknown", HealthText.ShortVersion(version));
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-05")]
    public void IssueTextListsVersionsAndEveryRowById()
    {
        BuildId build = BuildId.Create("27.1.1+2511875", "0.9.2562.0");
        FeatureRow[] rows =
        {
            new(Badge, new FeatureHealth(HealthKind.Ok, string.Empty)),
            new(Proof, new FeatureHealth(HealthKind.Disabled, "InvalidOperationException: T7UI test throw")),
            new(new FeatureInfo("squad-condition", "Squad condition", IsDev: false), new FeatureHealth(HealthKind.Unverified, string.Empty)),
            new(new FeatureInfo("jadedness", "Jadedness", IsDev: false), new FeatureHealth(HealthKind.Off, string.Empty)),
        };

        string text = HealthText.IssueText("0.0.1", build, "6.0.0-be.755+3fab71a", rows);

        Assert.Equal(
            "T7UI 0.0.1\n"
            + "Game 27.1.1+2511875 (GamePass 0.9.2562.0)\n"
            + "BepInEx 6.0.0-be.755+3fab71a\n"
            + "badge: OK\n"
            + "proof-staff-table: disabled: InvalidOperationException: T7UI test throw\n"
            + "squad-condition: not checked yet\n"
            + "jadedness: off",
            text);
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-05")]
    public void IssueTextWithoutABuildReadsGameUnknown()
    {
        string text = HealthText.IssueText("0.0.1", null, "6.0.0-be.755+3fab71a", Array.Empty<FeatureRow>());

        Assert.Equal("T7UI 0.0.1\nGame unknown\nBepInEx 6.0.0-be.755+3fab71a", text);
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-05")]
    public void IssueTextShowsTheSteamOrEpicStore()
    {
        BuildId build = BuildId.Create("27.1.1+2511875", null);

        string text = HealthText.IssueText("0.0.1", build, "6.0.0-be.755+3fab71a", Array.Empty<FeatureRow>());

        Assert.Contains("\nGame 27.1.1+2511875 (Steam/Epic)\n", text, StringComparison.Ordinal);
        Assert.False(text.EndsWith('\n'));
    }
}
