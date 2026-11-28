// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core.Settings;

using Xunit;

namespace T7UI.Core.Tests.Settings;

public sealed class ScreenSwitchesTests
{
    [Fact]
    [Trait("req", "REQ-SET-04")]
    public void TheDefaultHasEveryScreenOn()
    {
        ScreenSwitches screens = default;

        Assert.Equal(ScreenSwitches.AllOn, screens);
        Assert.All(ScreenCatalogue.All, screen => Assert.True(screens.IsOn(screen)));
    }

    [Fact]
    [Trait("req", "REQ-SET-04")]
    public void WithSwitchesOneScreenAndLeavesTheOriginal()
    {
        ScreenSwitches original = ScreenSwitches.AllOn;

        ScreenSwitches changed = original.With(Screen.SquadTable, false);

        Assert.False(changed.IsOn(Screen.SquadTable));
        Assert.True(changed.IsOn(Screen.TacticsTable));
        Assert.NotEqual(ScreenSwitches.AllOn, changed);
        Assert.True(original.IsOn(Screen.SquadTable));
    }

    [Fact]
    [Trait("req", "REQ-SET-04")]
    public void WithOnTurnsAScreenBackOn()
    {
        ScreenSwitches screens = ScreenSwitches.AllOn.With(Screen.MatchScreen, false).With(Screen.MatchScreen, true);

        Assert.True(screens.IsOn(Screen.MatchScreen));
        Assert.Equal(ScreenSwitches.AllOn, screens);
    }

    [Fact]
    [Trait("req", "REQ-SET-04")]
    public void AnUndefinedScreenReadsOnAndChangesNothing()
    {
        ScreenSwitches screens = ScreenSwitches.AllOn.With((Screen)12, false);

        Assert.Equal(ScreenSwitches.AllOn, screens);
        Assert.True(screens.IsOn((Screen)12));
    }

    [Fact]
    [Trait("req", "REQ-SET-04")]
    public void EqualSnapshotsCompareEqual()
    {
        ScreenSwitches a = ScreenSwitches.AllOn.With(Screen.StaffSearch, false).With(Screen.PlayerTooltip, false);
        ScreenSwitches b = ScreenSwitches.AllOn.With(Screen.PlayerTooltip, false).With(Screen.StaffSearch, false);

        Assert.True(a == b);
        Assert.False(a != b);
        Assert.True(a.Equals((object)b));
        Assert.Equal(a.GetHashCode(), b.GetHashCode());
        Assert.NotEqual(a, ScreenSwitches.AllOn);
        Assert.False(a.Equals("StaffSearch"));
    }

    [Fact]
    [Trait("req", "REQ-SET-04")]
    public void ChangedFindsExactlyTheScreensThatDiffer()
    {
        ScreenSwitches before = ScreenSwitches.AllOn.With(Screen.ClubStaff, false);
        ScreenSwitches after = ScreenSwitches.AllOn.With(Screen.SquadTable, false);

        List<Screen> changed = ScreenCatalogue.All.Where(screen => after.Changed(screen, before)).ToList();

        Assert.Equal(new[] { Screen.ClubStaff, Screen.SquadTable }, changed);
        Assert.DoesNotContain(ScreenCatalogue.All, screen => after.Changed(screen, after));
    }

    [Fact]
    [Trait("req", "REQ-SET-04")]
    public void ChangedForLooksOnlyAtTheFeaturesScreens()
    {
        ScreenSwitches before = ScreenSwitches.AllOn;
        ScreenSwitches after = before.With(Screen.TacticsTable, false);

        Assert.True(after.ChangedFor("squad-condition", before));
        Assert.True(after.ChangedFor("jadedness", before));
        Assert.False(after.ChangedFor("staff-numbers", before));
        Assert.False(after.ChangedFor("badge", before));
    }

    [Fact]
    [Trait("req", "REQ-SET-04")]
    public void ChangedForMergedTechnicalsLooksOnlyAtThePlayerScreens()
    {
        ScreenSwitches before = ScreenSwitches.AllOn;

        Assert.True(before.With(Screen.PlayerProfile, false).ChangedFor("merged-technicals", before));
        Assert.True(before.With(Screen.PlayerTooltip, false).ChangedFor("merged-technicals", before));
        Assert.False(before.With(Screen.MatchScreen, false).ChangedFor("merged-technicals", before));
        Assert.False(before.With(Screen.StaffProfile, false).ChangedFor("merged-technicals", before));
        Assert.False(before.With(Screen.PlayerTooltip, false).ChangedFor("match-tiles", before));
    }

    [Fact]
    [Trait("req", "REQ-SET-04")]
    public void ChangedForStaffSearchLooksOnlyAtTheStaffSearchScreen()
    {
        ScreenSwitches before = ScreenSwitches.AllOn;
        ScreenSwitches searchOff = before.With(Screen.StaffSearch, false);

        Assert.True(searchOff.ChangedFor("staff-search", before));
        Assert.True(before.ChangedFor("staff-search", searchOff));
        Assert.False(searchOff.ChangedFor("staff-numbers", before));
        Assert.False(before.With(Screen.StaffRecruitment, false).ChangedFor("staff-search", before));
        Assert.False(before.With(Screen.ClubStaff, false).ChangedFor("staff-search", before));
    }

    [Fact]
    [Trait("req", "REQ-SET-04")]
    public void MergedTechnicalsIsAllOffOnlyWithBothPlayerScreensOff()
    {
        ScreenSwitches profileOff = ScreenSwitches.AllOn.With(Screen.PlayerProfile, false);
        ScreenSwitches tooltipOff = ScreenSwitches.AllOn.With(Screen.PlayerTooltip, false);
        ScreenSwitches bothOff = profileOff.With(Screen.PlayerTooltip, false);

        Assert.False(ScreenSwitches.AllOn.AllOffFor("merged-technicals"));
        Assert.False(profileOff.AllOffFor("merged-technicals"));
        Assert.False(tooltipOff.AllOffFor("merged-technicals"));
        Assert.True(bothOff.AllOffFor("merged-technicals"));
        Assert.False(bothOff.AllOffFor("match-tiles"));
    }

    [Fact]
    [Trait("req", "REQ-SET-04")]
    public void StaffSearchIsAllOffWithItsOneScreenOffWhateverTheOtherStaffScreens()
    {
        ScreenSwitches searchOff = ScreenSwitches.AllOn.With(Screen.StaffSearch, false);
        ScreenSwitches othersOff = ScreenSwitches.AllOn
            .With(Screen.StaffProfile, false)
            .With(Screen.StaffRecruitment, false)
            .With(Screen.ClubStaff, false)
            .With(Screen.ManagerCreation, false);

        Assert.True(searchOff.AllOffFor("staff-search"));
        Assert.False(searchOff.AllOffFor("staff-numbers"));
        Assert.False(othersOff.AllOffFor("staff-search"));
        Assert.True(othersOff.AllOffFor("staff-numbers"));
    }

    [Fact]
    [Trait("req", "REQ-SET-04")]
    public void AFeatureIsAllOffOnlyWhenEveryOneOfItsScreensIsOff()
    {
        ScreenSwitches oneOff = ScreenSwitches.AllOn.With(Screen.SquadTable, false);
        ScreenSwitches bothOff = oneOff.With(Screen.TacticsTable, false);

        Assert.False(ScreenSwitches.AllOn.AllOffFor("squad-condition"));
        Assert.False(oneOff.AllOffFor("squad-condition"));
        Assert.True(bothOff.AllOffFor("squad-condition"));
        Assert.True(bothOff.AllOffFor("jadedness"));
        Assert.False(bothOff.AllOffFor("staff-numbers"));
    }

    [Fact]
    [Trait("req", "REQ-SET-04")]
    public void StaffNumbersNeedsAllFourOfItsScreensOff()
    {
        ScreenSwitches three = ScreenSwitches.AllOn
            .With(Screen.StaffProfile, false)
            .With(Screen.StaffRecruitment, false)
            .With(Screen.ClubStaff, false);

        Assert.False(three.AllOffFor("staff-numbers"));
        Assert.True(three.With(Screen.ManagerCreation, false).AllOffFor("staff-numbers"));
        Assert.False(three.With(Screen.ManagerCreation, false).AllOffFor("staff-search"));
    }

    [Fact]
    [Trait("req", "REQ-SET-04")]
    public void TheBadgeAndUnknownIdsAreNeverAllOff()
    {
        ScreenSwitches everyOff = ScreenSwitches.AllOn;
        foreach (Screen screen in ScreenCatalogue.All)
        {
            everyOff = everyOff.With(screen, false);
        }

        Assert.False(everyOff.AllOffFor("badge"));
        Assert.False(everyOff.AllOffFor("no-such-feature"));
        Assert.True(everyOff.AllOffFor("match-tiles"));
    }

    [Fact]
    [Trait("req", "REQ-SET-04")]
    public void OffListReadsNoneWhenEveryScreenIsOn()
    {
        Assert.Equal("none", ScreenSwitches.AllOn.OffList());
    }

    [Fact]
    [Trait("req", "REQ-SET-04")]
    public void OffListNamesTheOffScreensInKeyOrder()
    {
        ScreenSwitches screens = ScreenSwitches.AllOn.With(Screen.MatchScreen, false).With(Screen.StaffSearch, false);

        Assert.Equal("StaffSearch, MatchScreen", screens.OffList());
        Assert.Equal(screens.OffList(), screens.ToString());
    }
}
