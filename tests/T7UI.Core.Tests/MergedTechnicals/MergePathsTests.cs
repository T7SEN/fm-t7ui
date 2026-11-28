// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core.MergedTechnicals;

using Xunit;

namespace T7UI.Core.Tests.MergedTechnicals;

public sealed class MergePathsTests
{
    [Theory]
    [Trait("req", "REQ-PLAYER-01")]
    [InlineData("Person.AttributesTechnical")]
    [InlineData("player.AttributesTechnical")]
    [InlineData("SelectedPerson.AttributesTechnical")]
    public void TechnicalListPathsAreTechnical(string path)
    {
        Assert.Equal(ListRole.Technical, MergePaths.RoleOf(path));
    }

    [Theory]
    [Trait("req", "REQ-PLAYER-01")]
    [InlineData("Person.AttributesSetPieces")]
    [InlineData("player.AttributesSetPieces")]
    public void SetPiecesListPathsAreSetPieces(string path)
    {
        Assert.Equal(ListRole.SetPieces, MergePaths.RoleOf(path));
    }

    [Theory]
    [Trait("req", "REQ-PLAYER-03")]
    [InlineData("Person.AttributesTechnicalGoalkeeping")]
    [InlineData("player.AttributesGoalkeeping")]
    [InlineData("Person.AttributesMental")]
    [InlineData("Person.AttributesPhysical")]
    [InlineData("personsearch.AttributesSetPiecesFiltersAndCount")]
    [InlineData(".AttributesTechnical")]
    [InlineData("AttributesTechnical")]
    [InlineData("Person.attributestechnical")]
    [InlineData("")]
    [InlineData(null)]
    public void GoalkeeperAndOtherPathsAreNotOurs(string? path)
    {
        Assert.Equal(ListRole.None, MergePaths.RoleOf(path));
    }

    [Fact]
    [Trait("req", "REQ-PLAYER-02")]
    public void ThePrefixIsThePartBeforeTheEnd()
    {
        Assert.Equal("player", MergePaths.PrefixOf("player.AttributesTechnical"));
        Assert.Equal("Person", MergePaths.PrefixOf("Person.AttributesSetPieces"));
        Assert.Equal("a.b", MergePaths.PrefixOf("a.b.AttributesTechnical"));
        Assert.Null(MergePaths.PrefixOf("Person.AttributesMental"));
        Assert.Null(MergePaths.PrefixOf(null));
    }

    [Fact]
    [Trait("req", "REQ-PLAYER-02")]
    public void APairNeedsBothRolesAndTheSamePrefix()
    {
        Assert.True(MergePaths.IsPair("Person.AttributesTechnical", "Person.AttributesSetPieces"));
        Assert.True(MergePaths.IsPair("player.AttributesTechnical", "player.AttributesSetPieces"));
        Assert.False(MergePaths.IsPair("Person.AttributesTechnical", "player.AttributesSetPieces"));
        Assert.False(MergePaths.IsPair("Person.AttributesTechnical", "Persons.AttributesSetPieces"));
        Assert.False(MergePaths.IsPair("Person.AttributesSetPieces", "Person.AttributesTechnical"));
        Assert.False(MergePaths.IsPair("Person.AttributesTechnicalGoalkeeping", "Person.AttributesSetPieces"));
        Assert.False(MergePaths.IsPair(null, "Person.AttributesSetPieces"));
        Assert.False(MergePaths.IsPair("Person.AttributesTechnical", null));
    }

    [Theory]
    [Trait("req", "REQ-PLAYER-03")]
    [InlineData("attribute.AttributeTypeInfo.Name", true)]
    [InlineData("x.attribute.AttributeTypeInfo.Name", true)]
    [InlineData("attribute.AttributeTypeInfo.Description", false)]
    [InlineData("propertyValue", false)]
    [InlineData("AttributeTypeInfo.Name", false)]
    [InlineData(null, false)]
    public void TheNameTextIsFoundByItsBindingPath(string? path, bool expected)
    {
        Assert.Equal(expected, MergePaths.IsNameTextPath(path));
    }

    [Fact]
    [Trait("req", "REQ-PLAYER-02")]
    public void ThePlaceKeyNamesThePrefixAndTheContainer()
    {
        Assert.Equal("Person/Technical", MergePaths.PlaceKey("Person.AttributesTechnical", "Technical"));
        Assert.Equal("player/-", MergePaths.PlaceKey("player.AttributesTechnical", null));
        Assert.Equal("player/SetPieces", MergePaths.PlaceKey("player.AttributesSetPieces", "SetPieces"));
        Assert.Equal("?/x", MergePaths.PlaceKey("Person.AttributesMental", "x"));
    }
}
