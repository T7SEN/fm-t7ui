// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core.Health;

using Xunit;

namespace T7UI.Core.Tests.Health;

public sealed class HealthBookTests
{
    private const string Reason = "InvalidOperationException: T7UI test throw";

    private static readonly FeatureInfo Badge = new("badge", "Health badge", IsDev: false);
    private static readonly FeatureInfo Squad = new("squad-condition", "Squad condition", IsDev: false);
    private static readonly FeatureInfo Proof = new("proof-staff-table", "Staff table proof", IsDev: true);
    private static readonly FeatureInfo SelfBadge = new("badge", "Health badge", IsDev: false, CountsOnBadge: false);

    [Fact]
    [Trait("req", "REQ-HEALTH-01")]
    public void NewBookIsEmptyAtVersionZero()
    {
        HealthBook book = new();

        Assert.Equal(0, book.Version);
        Assert.False(book.SimulateAllDisabled);
        Assert.Empty(book.Rows());
        Assert.Equal(new HealthSummary(0, 0, BadgeLevel.Good), book.Summary());
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-01")]
    public void SwitchedOnFeatureStartsNotCheckedYet()
    {
        HealthBook book = new();

        book.Register(Badge, switchedOn: true);

        Assert.Equal(new FeatureHealth(HealthKind.Unverified, string.Empty), book.Get("badge"));
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-01")]
    public void SwitchedOffFeatureShowsOff()
    {
        HealthBook book = new();

        book.Register(Badge, switchedOn: false);

        Assert.Equal(new FeatureHealth(HealthKind.Off, string.Empty), book.Get("badge"));
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-01")]
    public void AWorkingFeatureCanGoBackToNotCheckedYet()
    {
        HealthBook book = new();
        book.Register(Badge, switchedOn: true);
        _ = book.MarkOk("badge");
        int version = book.Version;

        Assert.True(book.ClearOk("badge"));
        Assert.Equal(new FeatureHealth(HealthKind.Unverified, string.Empty), book.Get("badge"));
        Assert.Equal(version + 1, book.Version);

        Assert.False(book.ClearOk("badge"));
        Assert.True(book.MarkOk("badge"));
        Assert.Equal(new FeatureHealth(HealthKind.Ok, string.Empty), book.Get("badge"));
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-01")]
    public void ClearingADisabledOrUnknownFeatureShowsNoChange()
    {
        HealthBook book = new();
        book.Register(Badge, switchedOn: true);
        _ = book.MarkOk("badge");
        _ = book.Disable("badge", Reason);
        int version = book.Version;

        Assert.False(book.ClearOk("badge"));
        Assert.False(book.ClearOk("unknown"));
        Assert.Equal(new FeatureHealth(HealthKind.Disabled, Reason), book.Get("badge"));
        Assert.Equal(version, book.Version);
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-02")]
    public void EveryRegisterRaisesTheVersion()
    {
        HealthBook book = new();

        book.Register(Badge, switchedOn: true);
        book.Register(Proof, switchedOn: false);

        Assert.Equal(2, book.Version);
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-01")]
    public void RegisteringAnIdTwiceIsRefused()
    {
        HealthBook book = new();
        book.Register(Badge, switchedOn: true);

        _ = Assert.Throws<ArgumentException>(() => book.Register(new FeatureInfo("badge", "Other", IsDev: false), switchedOn: false));
        Assert.Single(book.Rows());
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-01")]
    public void IsRegisteredKnowsTheTable()
    {
        HealthBook book = new();
        book.Register(Badge, switchedOn: false);

        Assert.True(book.IsRegistered("badge"));
        Assert.False(book.IsRegistered("squad-condition"));
        Assert.False(book.IsRegistered("Badge"));
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-01")]
    public void UnknownIdsAreIgnored()
    {
        HealthBook book = new();
        book.Register(Badge, switchedOn: true);
        int version = book.Version;

        Assert.False(book.SetSwitch("nothing", true));
        Assert.False(book.MarkOk("nothing"));
        Assert.False(book.Disable("nothing", Reason));
        Assert.Null(book.Get("nothing"));
        Assert.Equal(version, book.Version);
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-01")]
    public void MarkOkTurnsNotCheckedYetIntoOk()
    {
        HealthBook book = new();
        book.Register(Badge, switchedOn: true);
        int version = book.Version;

        Assert.True(book.MarkOk("badge"));

        Assert.Equal(new FeatureHealth(HealthKind.Ok, string.Empty), book.Get("badge"));
        Assert.Equal(version + 1, book.Version);
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-02")]
    public void MarkOkAgainChangesNothing()
    {
        HealthBook book = new();
        book.Register(Badge, switchedOn: true);
        _ = book.MarkOk("badge");
        int version = book.Version;

        Assert.False(book.MarkOk("badge"));
        Assert.Equal(version, book.Version);
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-01")]
    public void MarkOkWhileSwitchedOffIsIgnored()
    {
        HealthBook book = new();
        book.Register(Badge, switchedOn: false);
        int version = book.Version;

        Assert.False(book.MarkOk("badge"));
        Assert.Equal(version, book.Version);

        _ = book.SetSwitch("badge", true);
        Assert.Equal(HealthKind.Unverified, book.Get("badge")!.Kind);
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-01")]
    public void SwitchingOffShowsOffAndSwitchingOnClearsTheProof()
    {
        HealthBook book = new();
        book.Register(Badge, switchedOn: true);
        _ = book.MarkOk("badge");

        Assert.True(book.SetSwitch("badge", false));
        Assert.Equal(new FeatureHealth(HealthKind.Off, string.Empty), book.Get("badge"));

        Assert.True(book.SetSwitch("badge", true));
        Assert.Equal(new FeatureHealth(HealthKind.Unverified, string.Empty), book.Get("badge"));
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-02")]
    public void SettingTheSameSwitchAgainKeepsTheState()
    {
        HealthBook book = new();
        book.Register(Badge, switchedOn: true);
        book.Register(Squad, switchedOn: false);
        _ = book.MarkOk("badge");
        int version = book.Version;

        Assert.False(book.SetSwitch("badge", true));
        Assert.False(book.SetSwitch("squad-condition", false));

        Assert.Equal(HealthKind.Ok, book.Get("badge")!.Kind);
        Assert.Equal(version, book.Version);
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-02")]
    public void SwitchChangesRaiseTheVersion()
    {
        HealthBook book = new();
        book.Register(Badge, switchedOn: true);
        int version = book.Version;

        _ = book.SetSwitch("badge", false);
        _ = book.SetSwitch("badge", true);

        Assert.Equal(version + 2, book.Version);
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-01")]
    public void DisableShowsTheReason()
    {
        HealthBook book = new();
        book.Register(Badge, switchedOn: true);
        int version = book.Version;

        Assert.True(book.Disable("badge", Reason));

        Assert.Equal(new FeatureHealth(HealthKind.Disabled, Reason), book.Get("badge"));
        Assert.Equal(version + 1, book.Version);
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-01")]
    public void DisableOfAnOkFeatureShowsDisabled()
    {
        HealthBook book = new();
        book.Register(Badge, switchedOn: true);
        _ = book.MarkOk("badge");

        Assert.True(book.Disable("badge", Reason));
        Assert.Equal(HealthKind.Disabled, book.Get("badge")!.Kind);
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-01")]
    public void FirstReasonIsKept()
    {
        HealthBook book = new();
        book.Register(Badge, switchedOn: true);
        _ = book.Disable("badge", Reason);
        int version = book.Version;

        Assert.False(book.Disable("badge", "type FM.UI.X not found"));

        Assert.Equal(Reason, book.Get("badge")!.Reason);
        Assert.Equal(version, book.Version);
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-01")]
    public void ReasonIsKeptOnOneLine()
    {
        HealthBook book = new();
        book.Register(Badge, switchedOn: true);

        _ = book.Disable("badge", "type FM.UI.X\r\nnot found");

        Assert.Equal("type FM.UI.X not found", book.Get("badge")!.Reason);
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-01")]
    public void DisabledFeatureIgnoresMarkOk()
    {
        HealthBook book = new();
        book.Register(Badge, switchedOn: true);
        _ = book.Disable("badge", Reason);
        int version = book.Version;

        Assert.False(book.MarkOk("badge"));

        Assert.Equal(HealthKind.Disabled, book.Get("badge")!.Kind);
        Assert.Equal(version, book.Version);
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-01")]
    public void ReasonSurvivesSwitchingOffAndOn()
    {
        HealthBook book = new();
        book.Register(Badge, switchedOn: true);
        _ = book.Disable("badge", Reason);

        Assert.True(book.SetSwitch("badge", false));
        Assert.Equal(new FeatureHealth(HealthKind.Off, string.Empty), book.Get("badge"));

        Assert.True(book.SetSwitch("badge", true));
        Assert.Equal(new FeatureHealth(HealthKind.Disabled, Reason), book.Get("badge"));
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-01")]
    public void DisableWhileSwitchedOffIsShownWhenSwitchedOn()
    {
        HealthBook book = new();
        book.Register(Badge, switchedOn: false);
        int version = book.Version;

        Assert.False(book.Disable("badge", Reason));
        Assert.Equal(new FeatureHealth(HealthKind.Off, string.Empty), book.Get("badge"));
        Assert.Equal(version, book.Version);

        Assert.True(book.SetSwitch("badge", true));
        Assert.Equal(new FeatureHealth(HealthKind.Disabled, Reason), book.Get("badge"));
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-01")]
    public void SwitchedOffDevFeatureIsLeftOutOfRowsAndSummary()
    {
        HealthBook book = new();
        book.Register(Badge, switchedOn: true);
        book.Register(Proof, switchedOn: false);

        IReadOnlyList<FeatureRow> rows = book.Rows();

        FeatureRow row = Assert.Single(rows);
        Assert.Equal("badge", row.Info.Id);
        Assert.Equal(new HealthSummary(1, 1, BadgeLevel.Good), book.Summary());
        Assert.Equal(new FeatureHealth(HealthKind.Off, string.Empty), book.Get("proof-staff-table"));
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-01")]
    public void SwitchedOnDevFeatureIsListed()
    {
        HealthBook book = new();
        book.Register(Badge, switchedOn: true);
        book.Register(Proof, switchedOn: false);

        Assert.True(book.SetSwitch("proof-staff-table", true));

        Assert.Equal(2, book.Rows().Count);
        Assert.Equal(new HealthSummary(2, 2, BadgeLevel.Good), book.Summary());
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-01")]
    public void SwitchedOffFeatureIsListedAsOff()
    {
        HealthBook book = new();
        book.Register(Squad, switchedOn: false);

        FeatureRow row = Assert.Single(book.Rows());

        Assert.Equal(Squad, row.Info);
        Assert.Equal(HealthKind.Off, row.Health.Kind);
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-01")]
    public void RowsFollowTableOrder()
    {
        HealthBook book = new();
        book.Register(Squad, switchedOn: true);
        book.Register(Proof, switchedOn: true);
        book.Register(Badge, switchedOn: true);

        IReadOnlyList<FeatureRow> rows = book.Rows();

        Assert.Equal(3, rows.Count);
        Assert.Equal("squad-condition", rows[0].Info.Id);
        Assert.Equal("proof-staff-table", rows[1].Info.Id);
        Assert.Equal("badge", rows[2].Info.Id);
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-01")]
    public void RowsAreSnapshotsThatKeepTheirState()
    {
        HealthBook book = new();
        book.Register(Badge, switchedOn: true);
        IReadOnlyList<FeatureRow> before = book.Rows();

        _ = book.MarkOk("badge");
        IReadOnlyList<FeatureRow> after = book.Rows();

        Assert.Equal(HealthKind.Unverified, before[0].Health.Kind);
        Assert.Equal(HealthKind.Ok, after[0].Health.Kind);
        Assert.NotSame(before, after);
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-02")]
    public void SummaryCountsNotCheckedYetAsWorking()
    {
        HealthBook book = new();
        book.Register(Badge, switchedOn: true);
        book.Register(Squad, switchedOn: true);
        _ = book.MarkOk("badge");

        Assert.Equal(new HealthSummary(2, 2, BadgeLevel.Good), book.Summary());
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-02")]
    public void SummaryWarnsWhenSomeAreDisabled()
    {
        HealthBook book = new();
        book.Register(Badge, switchedOn: true);
        book.Register(Squad, switchedOn: true);
        _ = book.Disable("squad-condition", Reason);

        Assert.Equal(new HealthSummary(1, 2, BadgeLevel.Warn), book.Summary());
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-02")]
    public void SummaryIsBadWhenEverySwitchedOnFeatureIsDisabled()
    {
        HealthBook book = new();
        book.Register(Badge, switchedOn: true);
        book.Register(Squad, switchedOn: true);
        _ = book.Disable("badge", Reason);
        _ = book.Disable("squad-condition", Reason);

        Assert.Equal(new HealthSummary(0, 2, BadgeLevel.Bad), book.Summary());
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-02")]
    public void SummaryLeavesSwitchedOffFeaturesOut()
    {
        HealthBook book = new();
        book.Register(Badge, switchedOn: true);
        book.Register(Squad, switchedOn: false);
        _ = book.Disable("squad-condition", Reason);

        Assert.Equal(new HealthSummary(1, 1, BadgeLevel.Good), book.Summary());
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-02")]
    public void FeatureThatDoesNotCountOnTheBadgeIsListedButNotCounted()
    {
        HealthBook book = new();
        book.Register(SelfBadge, switchedOn: true);
        book.Register(Squad, switchedOn: true);
        _ = book.MarkOk("badge");

        Assert.Equal(2, book.Rows().Count);
        Assert.Equal(new HealthSummary(1, 1, BadgeLevel.Good), book.Summary());
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-04")]
    public void WorkingBadgeDoesNotKeepTheCountAboveZeroWhenEverythingElseFails()
    {
        HealthBook book = new();
        book.Register(SelfBadge, switchedOn: true);
        book.Register(Proof, switchedOn: true);
        _ = book.MarkOk("badge");
        _ = book.Disable("proof-staff-table", Reason);

        Assert.Equal(new HealthSummary(0, 1, BadgeLevel.Bad), book.Summary());
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-02")]
    public void OnlyTheBadgeSwitchedOnReadsNoneOfNone()
    {
        HealthBook book = new();
        book.Register(SelfBadge, switchedOn: true);

        Assert.Equal(new HealthSummary(0, 0, BadgeLevel.Good), book.Summary());
        Assert.Single(book.Rows());
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-02")]
    public void NothingSwitchedOnIsGood()
    {
        HealthBook book = new();
        book.Register(Badge, switchedOn: false);
        book.Register(Squad, switchedOn: false);

        Assert.Equal(new HealthSummary(0, 0, BadgeLevel.Good), book.Summary());
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-04")]
    public void SimulationShowsEverySwitchedOnFeatureDisabled()
    {
        HealthBook book = new();
        book.Register(Badge, switchedOn: true);
        book.Register(Squad, switchedOn: true);
        book.Register(new FeatureInfo("jadedness", "Jadedness", IsDev: false), switchedOn: false);
        _ = book.MarkOk("badge");
        int version = book.Version;

        book.SimulateAllDisabled = true;

        Assert.True(book.SimulateAllDisabled);
        Assert.Equal(new FeatureHealth(HealthKind.Disabled, HealthBook.SimulatedReason), book.Get("badge"));
        Assert.Equal(new FeatureHealth(HealthKind.Disabled, HealthBook.SimulatedReason), book.Get("squad-condition"));
        Assert.Equal(new FeatureHealth(HealthKind.Off, string.Empty), book.Get("jadedness"));
        Assert.Equal(new HealthSummary(0, 2, BadgeLevel.Bad), book.Summary());
        Assert.Equal(version + 1, book.Version);
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-04")]
    public void SimulationKeepsARealReason()
    {
        HealthBook book = new();
        book.Register(Badge, switchedOn: true);
        _ = book.Disable("badge", Reason);

        book.SimulateAllDisabled = true;

        Assert.Equal(Reason, book.Get("badge")!.Reason);
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-04")]
    public void SimulationOffBringsTheRealStatesBack()
    {
        HealthBook book = new();
        book.Register(Badge, switchedOn: true);
        book.Register(Squad, switchedOn: true);
        _ = book.MarkOk("badge");
        book.SimulateAllDisabled = true;
        int version = book.Version;

        book.SimulateAllDisabled = false;

        Assert.Equal(HealthKind.Ok, book.Get("badge")!.Kind);
        Assert.Equal(HealthKind.Unverified, book.Get("squad-condition")!.Kind);
        Assert.Equal(new HealthSummary(2, 2, BadgeLevel.Good), book.Summary());
        Assert.Equal(version + 1, book.Version);
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-04")]
    public void SettingTheSimulationAgainIsNotAChange()
    {
        HealthBook book = new();
        book.Register(Badge, switchedOn: true);
        book.SimulateAllDisabled = true;
        int version = book.Version;

        book.SimulateAllDisabled = true;

        Assert.Equal(version, book.Version);
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-04")]
    public void SimulationWithNothingSwitchedOnChangesNoRow()
    {
        HealthBook book = new();
        book.Register(Badge, switchedOn: false);
        int version = book.Version;

        book.SimulateAllDisabled = true;

        Assert.True(book.SimulateAllDisabled);
        Assert.Equal(version, book.Version);
        Assert.Equal(HealthKind.Off, book.Get("badge")!.Kind);
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-04")]
    public void MarkOkDuringTheSimulationShowsOkAfterIt()
    {
        HealthBook book = new();
        book.Register(Badge, switchedOn: true);
        book.SimulateAllDisabled = true;
        int version = book.Version;

        Assert.False(book.MarkOk("badge"));
        Assert.Equal(version, book.Version);
        Assert.Equal(HealthKind.Disabled, book.Get("badge")!.Kind);

        book.SimulateAllDisabled = false;
        Assert.Equal(HealthKind.Ok, book.Get("badge")!.Kind);
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-04")]
    public void DisableDuringTheSimulationShowsTheRealReason()
    {
        HealthBook book = new();
        book.Register(Badge, switchedOn: true);
        book.SimulateAllDisabled = true;
        int version = book.Version;

        Assert.True(book.Disable("badge", Reason));
        Assert.Equal(new FeatureHealth(HealthKind.Disabled, Reason), book.Get("badge"));
        Assert.Equal(version + 1, book.Version);

        book.SimulateAllDisabled = false;
        Assert.Equal(new FeatureHealth(HealthKind.Disabled, Reason), book.Get("badge"));
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-04")]
    public void SwitchingOnDuringTheSimulationShowsTheSimulatedReason()
    {
        HealthBook book = new();
        book.Register(Badge, switchedOn: false);
        book.SimulateAllDisabled = true;

        Assert.True(book.SetSwitch("badge", true));

        Assert.Equal(new FeatureHealth(HealthKind.Disabled, HealthBook.SimulatedReason), book.Get("badge"));
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-04")]
    public void SimulationAppliesToRows()
    {
        HealthBook book = new();
        book.Register(Badge, switchedOn: true);
        book.SimulateAllDisabled = true;

        FeatureRow row = Assert.Single(book.Rows());

        Assert.Equal(new FeatureHealth(HealthKind.Disabled, HealthBook.SimulatedReason), row.Health);
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-02")]
    public void CallsFromManyThreadsCountEachChangeOnce()
    {
        HealthBook book = new();
        for (int i = 0; i < 50; i++)
        {
            book.Register(new FeatureInfo("f" + i, "Feature " + i, IsDev: false), switchedOn: true);
        }

        _ = Parallel.For(0, 2000, i =>
        {
            _ = book.MarkOk("f" + (i % 50));
            _ = book.Rows();
            _ = book.Summary();
        });

        Assert.Equal(100, book.Version);
        Assert.Equal(new HealthSummary(50, 50, BadgeLevel.Good), book.Summary());
        Assert.All(book.Rows(), row => Assert.Equal(HealthKind.Ok, row.Health.Kind));
    }
}
