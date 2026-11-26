// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core.StaffTable;

using Xunit;

namespace T7UI.Core.Tests.StaffTable;

public sealed class StaffTableClassTests
{
    [Theory]
    [Trait("req", "REQ-STAFF-04")]
    [InlineData("personsearch.PersonList")]
    [InlineData("Team.Manager.HumanPersonSearch.PersonList")]
    [InlineData("PERSONSEARCH.PERSONLIST")]
    public void PersonSearchListsAreStaffSearch(string path)
    {
        Assert.True(StaffTableClass.IsStaffSearchList(path));
        Assert.Equal(StaffFeature.Search, StaffTableClass.FeatureOf(path));
    }

    [Theory]
    [Trait("req", "REQ-STAFF-03")]
    [InlineData("PersonList")]
    [InlineData("applicants")]
    [InlineData("Team.StaffAllList")]
    [InlineData("Team.TeamContainer.Scouts")]
    [InlineData("personsearch.PersonList.Extra")]
    [InlineData("")]
    [InlineData(null)]
    public void EveryOtherListIsStaffNumbers(string? path)
    {
        Assert.False(StaffTableClass.IsStaffSearchList(path));
        Assert.Equal(StaffFeature.Numbers, StaffTableClass.FeatureOf(path));
    }

    [Fact]
    [Trait("req", "REQ-STAFF-04")]
    public void FeatureIdsMatchTheCatalogue()
    {
        Assert.Equal("staff-numbers", StaffFeatures.Id(StaffFeature.Numbers));
        Assert.Equal("staff-search", StaffFeatures.Id(StaffFeature.Search));
        Assert.NotNull(T7UI.Core.Health.FeatureCatalogue.Find(StaffFeatures.NumbersId));
        Assert.NotNull(T7UI.Core.Health.FeatureCatalogue.Find(StaffFeatures.SearchId));
    }
}
