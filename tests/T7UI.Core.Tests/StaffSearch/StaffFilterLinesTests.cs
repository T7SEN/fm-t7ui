// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core.StaffSearch;

using Xunit;

namespace T7UI.Core.Tests.StaffSearch;

public sealed class StaffFilterLinesTests
{
    [Fact]
    [Trait("req", "REQ-STAFF-05")]
    public void EveryLineStartsWithTheProductAndFeature()
    {
        string[] lines =
        {
            StaffFilterLines.Installed(),
            StaffFilterLines.GateMatched(FilterPlace.RuleRows, "inputs-combobox-default-default", "rule.minvalue", "Filter.AttributeRules"),
            StaffFilterLines.GateRejected("rule.minvalue", "Filter.CompareRules"),
            StaffFilterLines.ListMatched(FilterPlace.PickAttributes),
            StaffFilterLines.Applied(FilterPlace.RuleRows),
            StaffFilterLines.WordsRead(9, 18, "Unsuited", "1:1-3 8:20"),
            StaffFilterLines.BandsDiffer("1:1-3 8:20"),
            StaffFilterLines.BandsUnreadable("1 1 2"),
            StaffFilterLines.RuleListDropdown("inputs-combobox-default-default", "rule.minvalue", "Filter.AttributeRules", matched: true),
            StaffFilterLines.WordsMissing(),
            StaffFilterLines.Overflow(256),
            StaffFilterLines.SwitchedLive(true, 3),
        };

        foreach (string line in lines)
        {
            Assert.StartsWith("T7UI staff-search ", line);
            Assert.DoesNotContain('\n', line);
            Assert.DoesNotContain('\r', line);
        }
    }

    [Fact]
    [Trait("req", "REQ-STAFF-05")]
    public void GateLinesNameThePlaceAndPaths()
    {
        string line = StaffFilterLines.GateMatched(FilterPlace.RuleRows, "inputs-combobox-default-default", "rule.minvalue", "Filter.AttributeRules");
        Assert.Contains("rule rows", line);
        Assert.Contains("#inputs-combobox-default-default", line);
        Assert.Contains("rule.minvalue", line);
        Assert.Contains("Filter.AttributeRules", line);

        string pick = StaffFilterLines.GateMatched(FilterPlace.PickAttributes, null, "personsearch.AttributesMinValue", null);
        Assert.Contains("(unnamed)", pick);
        Assert.Contains("(no list)", pick);
    }

    [Fact]
    [Trait("req", "REQ-STAFF-05")]
    public void LongPartsAreCutToOneLine()
    {
        string line = StaffFilterLines.GateRejected(new string('a', 500) + "\nb", null);
        Assert.DoesNotContain('\n', line);
        Assert.True(line.Length < 300);
    }

    [Fact]
    [Trait("req", "REQ-STAFF-05")]
    public void SwitchLinesSayOnOrOff()
    {
        Assert.Contains(" on ", StaffFilterLines.SwitchedLive(true, 1));
        Assert.Contains(" off ", StaffFilterLines.SwitchedLive(false, 0));
        Assert.Contains("1 level text", StaffFilterLines.SwitchedLive(true, 1));
        Assert.Contains("2 level texts", StaffFilterLines.SwitchedLive(true, 2));
    }

    [Fact]
    [Trait("req", "REQ-STAFF-05")]
    public void TheWordsLineNamesTheGamesRanges()
    {
        string line = StaffFilterLines.WordsRead(9, 18, "Unsuited", "1:1-3 8:20");
        Assert.Contains("\"Unsuited\"", line);
        Assert.Contains("1:1-3 8:20", line);
    }

    [Fact]
    [Trait("req", "REQ-REL-06")]
    public void TheWordsLineTakesTheSingularForACountOfOne()
    {
        Assert.Contains("1 band, 1 distinct level word read", StaffFilterLines.WordsRead(1, 1, "Unsuited", "1:1-20"));
        Assert.Contains("9 bands, 18 distinct level words read", StaffFilterLines.WordsRead(9, 18, "Unsuited", "1:1-3 8:20"));
    }

    [Fact]
    [Trait("req", "REQ-STAFF-05")]
    public void TheBandCheckLinesNameTheGamesBands()
    {
        Assert.StartsWith("T7UI staff-search filters: ", StaffFilterLines.BandsUnreadable("1 1 2"));
        Assert.Contains("1:1-3 8:20", StaffFilterLines.BandsDiffer("1:1-3 8:20"));
        Assert.Contains("1 1 2", StaffFilterLines.BandsUnreadable("1 1 2"));
    }

    [Fact]
    [Trait("req", "REQ-STAFF-05")]
    public void TheRuleListLineSaysWhetherTheGateMatched()
    {
        string matched = StaffFilterLines.RuleListDropdown("inputs-combobox-default-default", "rule.minvalue", "Filter.AttributeRules", matched: true);
        Assert.Contains("#inputs-combobox-default-default", matched);
        Assert.Contains("selection rule.minvalue", matched);
        Assert.Contains("Filter.AttributeRules", matched);
        Assert.Contains("gate matched", matched);

        string other = StaffFilterLines.RuleListDropdown(null, null, "Filter.AttributeRules", matched: false);
        Assert.Contains("(unnamed)", other);
        Assert.Contains("(none)", other);
        Assert.Contains("gate did not match", other);
    }

    [Fact]
    [Trait("req", "REQ-SET-05")]
    public void FactLinesAreDebugLines()
    {
        string[] facts =
        {
            StaffFilterLines.WordsRead(9, 18, "Unsuited", "1:1-3 8:20"),
            StaffFilterLines.BandsDiffer("1:1-3 8:20"),
            StaffFilterLines.RuleListDropdown("inputs-combobox-default-default", "rule.minvalue", "Filter.AttributeRules", matched: true),
            StaffFilterLines.WordsMissing(),
        };

        foreach (string line in facts)
        {
            Assert.StartsWith("T7UI staff-search debug: filters ", line);
            Assert.DoesNotContain("fact:", line);
        }

        Assert.Equal(
            "T7UI staff-search debug: filters the level words are not loaded yet; level filters keep the game's words until they are",
            StaffFilterLines.WordsMissing());
    }

    [Fact]
    [Trait("req", "REQ-SET-05")]
    public void EveryoneSeesLinesAreNotDebugLines()
    {
        Assert.DoesNotContain("debug:", StaffFilterLines.Installed());
        Assert.DoesNotContain("debug:", StaffFilterLines.BandsUnreadable("1 1 2"));
        Assert.DoesNotContain("debug:", StaffFilterLines.SwitchedLive(false, 2));
        Assert.DoesNotContain("debug:", StaffFilterLines.Overflow(256));
    }
}
