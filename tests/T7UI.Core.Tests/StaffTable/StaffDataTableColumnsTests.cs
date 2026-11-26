// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core.StaffTable;

using Xunit;

namespace T7UI.Core.Tests.StaffTable;

public sealed class StaffDataTableColumnsTests
{
    [Theory]
    [Trait("req", "REQ-STAFF-03")]
    [InlineData("propertyvalue")]
    [InlineData("ability")]
    [InlineData("PropertyValue")]
    public void TheDataTableWordColumnsAreCandidates(string columnId)
    {
        Assert.True(StaffDataTableColumns.IsCandidate(columnId));
    }

    [Theory]
    [Trait("req", "REQ-STAFF-03")]
    [InlineData("displayvalue")]
    [InlineData("attribute")]
    [InlineData("keyattribute")]
    [InlineData("")]
    [InlineData(null)]
    public void OtherColumnsAreNotCandidates(string? columnId)
    {
        Assert.False(StaffDataTableColumns.IsCandidate(columnId));
    }

    [Theory]
    [Trait("req", "REQ-STAFF-03")]
    [InlineData("CoachingAttributesDataTableFactory", "propertyvalue")]
    [InlineData("MentalAttributesDataTableFactory", "propertyvalue")]
    [InlineData("NonPlayerViewableAttributesDataTableFactory", "ability")]
    public void EachFactoryOwnsItsWordColumn(string factory, string columnId)
    {
        Assert.True(StaffDataTableColumns.FactoryMatches(factory, columnId));
    }

    [Theory]
    [Trait("req", "REQ-STAFF-03")]
    [InlineData("AgentTableFactory", "ability")]
    [InlineData("WelcomePackPlayersTableFactory", "ability")]
    [InlineData("CoachingAttributesDataTableFactory", "ability")]
    [InlineData("NonPlayerViewableAttributesDataTableFactory", "propertyvalue")]
    [InlineData(null, "ability")]
    [InlineData("MentalAttributesDataTableFactory", null)]
    public void AColumnIdAloneNeverMatches(string? factory, string? columnId)
    {
        Assert.False(StaffDataTableColumns.FactoryMatches(factory, columnId));
    }

    [Fact]
    [Trait("req", "REQ-STAFF-03")]
    public void TheTemplateParameterIsPropertyValue()
    {
        Assert.Equal("PropertyValue", StaffDataTableColumns.TemplateValueParameter);
    }
}
