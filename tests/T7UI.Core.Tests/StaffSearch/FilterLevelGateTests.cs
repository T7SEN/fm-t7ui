// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core.StaffSearch;

using Xunit;

namespace T7UI.Core.Tests.StaffSearch;

public sealed class FilterLevelGateTests
{
    [Theory]
    [Trait("req", "REQ-STAFF-05")]
    [InlineData("rule.minvalue", "Filter.AttributeRules")]
    [InlineData("rule.maxvalue", "Filter.AttributeRules")]
    [InlineData("rule.MinValue", "filter.attributerules")]
    public void RuleRowLevelsMatchOnlyInTheAttributeRuleList(string selection, string list)
    {
        Assert.True(FilterLevelGate.NeedsListPath(selection));
        Assert.Equal(FilterPlace.RuleRows, FilterLevelGate.PlaceOf(selection, list));
    }

    [Theory]
    [Trait("req", "REQ-STAFF-05")]
    [InlineData("rule.minvalue", "Filter.CompareRules")]
    [InlineData("rule.maxvalue", null)]
    [InlineData("rule.minvalue", "")]
    [InlineData("rule.minvalue", "Filter.AttributeRules.Extra")]
    public void RuleValuesOutsideTheAttributeRuleListDoNotMatch(string selection, string? list)
    {
        Assert.Equal(FilterPlace.None, FilterLevelGate.PlaceOf(selection, list));
    }

    [Theory]
    [Trait("req", "REQ-STAFF-05")]
    [InlineData("personsearch.AttributesMinValue")]
    [InlineData("personsearch.AttributesMaxValue")]
    [InlineData("personsearch.attributesminvalue")]
    public void PickAttributesLevelsMatchWithoutAList(string selection)
    {
        Assert.False(FilterLevelGate.NeedsListPath(selection));
        Assert.Equal(FilterPlace.PickAttributes, FilterLevelGate.PlaceOf(selection, null));
    }

    [Theory]
    [Trait("req", "REQ-STAFF-05")]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("rule.selectedcompareflag")]
    [InlineData("personsearch.selectedattributescompareflag")]
    [InlineData("filter.filterrulestaffrole.filtervalue")]
    [InlineData("filter.filterruleemployed.filtervalue")]
    [InlineData("Filter.FilterRuleWorldReputation.FilterValue")]
    [InlineData("rule.filtervalue")]
    [InlineData("value")]
    [InlineData("rule.minvalue.id")]
    public void EveryOtherDropdownDoesNotMatch(string? selection)
    {
        Assert.False(FilterLevelGate.NeedsListPath(selection));
        Assert.Equal(FilterPlace.None, FilterLevelGate.PlaceOf(selection, FilterLevelGate.RuleListPath));
    }

    [Theory]
    [Trait("req", "REQ-STAFF-05")]
    [InlineData("text", "row.Name", true)]
    [InlineData("text", "row.name", true)]
    [InlineData("text", "row.Text", false)]
    [InlineData("label", "row.Name", false)]
    [InlineData("TooltipLabel", null, false)]
    [InlineData(null, "row.Name", false)]
    [InlineData("text", null, false)]
    public void OnlyTheRowNameTextIsALevelText(string? name, string? path, bool expected)
    {
        Assert.Equal(expected, FilterLevelGate.IsLevelText(name, path));
    }

    [Fact]
    [Trait("req", "REQ-STAFF-05")]
    public void PlacesHaveReadableNames()
    {
        Assert.Equal("rule rows", FilterLevelGate.Name(FilterPlace.RuleRows));
        Assert.Equal("Pick Attributes", FilterLevelGate.Name(FilterPlace.PickAttributes));
        Assert.Equal("none", FilterLevelGate.Name(FilterPlace.None));
    }

    [Theory]
    [Trait("req", "REQ-STAFF-05")]
    [InlineData("Filter.AttributeRules", true)]
    [InlineData("filter.attributerules", true)]
    [InlineData("Filter.CompareRules", false)]
    [InlineData("Filter.AttributeRules.Extra", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void OnlyTheAttributeRuleListIsTheRuleList(string? listPath, bool expected)
    {
        Assert.Equal(expected, FilterLevelGate.IsRuleList(listPath));
    }
}
