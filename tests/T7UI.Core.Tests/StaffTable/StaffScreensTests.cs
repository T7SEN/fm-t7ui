// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core.Settings;
using T7UI.Core.StaffTable;

using Xunit;

namespace T7UI.Core.Tests.StaffTable;

public sealed class StaffScreensTests
{
    [Theory]
    [Trait("req", "REQ-SET-04")]
    [InlineData("personsearch.PersonList", "NonPlayerTableFactory")]
    [InlineData("Team.Manager.HumanPersonSearch.PersonList", null)]
    [InlineData("PERSONSEARCH.PERSONLIST", null)]
    public void StaffSearchListsAreStaffSearch(string path, string? factory)
    {
        Assert.Equal(Screen.StaffSearch, StaffScreens.ForTable(path, factory));
    }

    [Fact]
    [Trait("req", "REQ-SET-04")]
    public void TheSearchListWinsOverAnyFactory()
    {
        Assert.Equal(Screen.StaffSearch, StaffScreens.ForTable("personsearch.PersonList", StaffScreens.RecruitmentFactory));
        Assert.Equal(Screen.StaffSearch, StaffScreens.ForTable("personsearch.PersonList", StaffScreens.CoachingFactory));
    }

    [Theory]
    [Trait("req", "REQ-SET-04")]
    [InlineData("Team.TeamContainer.Scouts", null)]
    [InlineData("Team.TeamContainer.Analysts", null)]
    [InlineData("team.teamcontainer.scouts", null)]
    [InlineData("focus.Team.TeamContainer.Analysts", null)]
    [InlineData("applicants", null)]
    [InlineData("Advert.Applicants", null)]
    [InlineData("SomeOtherList", "RecruitmentFocusStaffTableFactory")]
    [InlineData(null, "RecruitmentFocusStaffTableFactory")]
    public void RecruitmentListsAndTheRecruitmentFactoryAreStaffRecruitment(string? path, string? factory)
    {
        Assert.Equal(Screen.StaffRecruitment, StaffScreens.ForTable(path, factory));
    }

    [Theory]
    [Trait("req", "REQ-SET-04")]
    [InlineData("coachingAttributes", null)]
    [InlineData("uimanager.CoachingAttributes", null)]
    [InlineData("COACHINGATTRIBUTES", null)]
    [InlineData("mentalAttributes", "MentalAttributesDataTableFactory")]
    [InlineData(null, "CoachingAttributesDataTableFactory")]
    [InlineData("", "MentalAttributesDataTableFactory")]
    public void ManagerCreationListsAndFactoriesAreManagerCreation(string? path, string? factory)
    {
        Assert.Equal(Screen.ManagerCreation, StaffScreens.ForTable(path, factory));
    }

    [Theory]
    [Trait("req", "REQ-SET-04")]
    [InlineData("PersonList", "NonPlayerTableFactory")]
    [InlineData("Team.StaffAllList", null)]
    [InlineData("keyattributes", "NonPlayerViewableAttributesDataTableFactory")]
    [InlineData("JobApplicants", null)]
    [InlineData("Team.TeamContainer.ScoutsExtra", null)]
    [InlineData("personsearch.PersonList.Extra", null)]
    [InlineData("", "")]
    [InlineData(null, null)]
    public void EveryOtherStaffTableIsClubStaff(string? path, string? factory)
    {
        Assert.Equal(Screen.ClubStaff, StaffScreens.ForTable(path, factory));
    }

    [Fact]
    [Trait("req", "REQ-SET-04")]
    public void FactoryNamesAreMatchedExactly()
    {
        Assert.Equal(Screen.ClubStaff, StaffScreens.ForTable(null, "recruitmentfocusstafftablefactory"));
        Assert.Equal(Screen.ClubStaff, StaffScreens.ForTable(null, "CoachingAttributesDataTableFactory2"));
    }

    [Theory]
    [Trait("req", "REQ-SET-04")]
    [InlineData(StaffCellShape.Profile, Screen.StaffProfile)]
    [InlineData(StaffCellShape.Scout, Screen.StaffRecruitment)]
    [InlineData(StaffCellShape.Table, Screen.StaffProfile)]
    [InlineData(StaffCellShape.DataTable, Screen.StaffProfile)]
    public void LooseCellsFollowTheirShape(StaffCellShape shape, Screen expected)
    {
        Assert.Equal(expected, StaffScreens.ForLooseCell(shape));
    }

    [Fact]
    [Trait("req", "REQ-SET-04")]
    public void EveryTableScreenGatesTheTablesFeature()
    {
        // A staff search table is gated by staff-search, every other staff table by staff-numbers.
        Assert.Contains(StaffScreens.ForTable("personsearch.PersonList", null), ScreenCatalogue.ScreensFor(StaffFeatures.SearchId));
        Assert.Contains(StaffScreens.ForTable("Team.TeamContainer.Scouts", null), ScreenCatalogue.ScreensFor(StaffFeatures.NumbersId));
        Assert.Contains(StaffScreens.ForTable("coachingAttributes", null), ScreenCatalogue.ScreensFor(StaffFeatures.NumbersId));
        Assert.Contains(StaffScreens.ForTable("PersonList", null), ScreenCatalogue.ScreensFor(StaffFeatures.NumbersId));
        Assert.Contains(StaffScreens.ForLooseCell(StaffCellShape.Profile), ScreenCatalogue.ScreensFor(StaffFeatures.NumbersId));
        Assert.Contains(StaffScreens.ForLooseCell(StaffCellShape.Scout), ScreenCatalogue.ScreensFor(StaffFeatures.NumbersId));
    }
}
