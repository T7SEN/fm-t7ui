// SPDX-License-Identifier: GPL-3.0-only
using System.Globalization;

using T7UI.Core.Squad;

using Xunit;

namespace T7UI.Core.Tests.Squad;

public sealed class SquadHeaderLinesTests
{
    [Fact]
    [Trait("req", "REQ-SQUAD-05")]
    public void TheInstalledLineNamesThePatchedMethods()
    {
        Assert.Equal(
            "T7UI squad-condition full headers installed: postfixes on SI.Bindable.StreamedTable.BindHeader, OnAttachToPanel and "
            + "OnDetachFromPanel, and StreamedTable.Header.SetText; target columns show the game's full column names",
            SquadHeaderLines.Installed());
    }

    [Fact]
    [Trait("req", "REQ-SQUAD-05")]
    public void TheAppliedLineNamesTheColumnTheIdAndBothTexts()
    {
        string line = SquadHeaderLines.Applied(SquadTableKind.Tactics, "condition", "PlayerConditionCell", 26889, "Condition", "Cond");

        Assert.Equal(
            "T7UI squad-condition full header applied: Tactics column condition (cell PlayerConditionCell) shows text id 26889 \"Condition\" in place of \"Cond\"",
            line);
    }

    [Fact]
    [Trait("req", "REQ-SQUAD-05")]
    public void AMissingGameTextShowsEmpty()
    {
        string line = SquadHeaderLines.Applied(SquadTableKind.Squad, "morale", "PlayerMoraleCell", 13695, "Morale", null);

        Assert.EndsWith("shows text id 13695 \"Morale\" in place of \"\"", line);
    }

    [Fact]
    [Trait("req", "REQ-SET-02")]
    public void TheWalkAndSwitchLinesCountHeadersAndTables()
    {
        Assert.Equal("T7UI squad-condition full headers on the open screens: 5 headers in 2 tables", SquadHeaderLines.FirstWalk(5, 2, 0));
        Assert.Equal("T7UI squad-condition full headers switched on live: 3 headers in 1 table", SquadHeaderLines.SwitchedOn(3, 1, 0));
        Assert.Equal("T7UI squad-condition full headers switched off live: 4 headers back to the game's text", SquadHeaderLines.SwitchedOff(4, 0));
        Assert.Equal("T7UI squad-condition full headers removed: 2 headers back to the game's text", SquadHeaderLines.Removed(2, 0));
    }

    [Fact]
    [Trait("req", "REQ-REL-06")]
    public void ACountOfOneTakesTheSingular()
    {
        Assert.Equal("T7UI squad-condition full headers on the open screens: 1 header in 1 table", SquadHeaderLines.FirstWalk(1, 1, 0));
        Assert.Equal("T7UI squad-condition full headers switched on live: 1 header in 1 table; 1 failed", SquadHeaderLines.SwitchedOn(1, 1, 1));
        Assert.Equal("T7UI squad-condition full headers switched off live: 1 header back to the game's text", SquadHeaderLines.SwitchedOff(1, 0));
        Assert.Equal("T7UI squad-condition full headers removed: 1 header back to the game's text", SquadHeaderLines.Removed(1, 0));
        Assert.Equal(
            "T7UI squad-condition full headers stopped: header tick stopped after repeated errors; 1 header back to the game's text; the cells go on",
            SquadHeaderLines.Stopped("header tick", 1, 0));
    }

    [Fact]
    [Trait("req", "REQ-CORE-03")]
    public void FailuresAreAddedOnlyWhenThereAreSome()
    {
        Assert.Equal("T7UI squad-condition full headers on the open screens: 5 headers in 2 tables; 1 failed", SquadHeaderLines.FirstWalk(5, 2, 1));
        Assert.Equal("T7UI squad-condition full headers removed: 0 headers back to the game's text; 3 failed", SquadHeaderLines.Removed(0, 3));
    }

    [Fact]
    [Trait("req", "REQ-CORE-04")]
    public void TheStoppedLineNamesTheToolAndSaysTheCellsGoOn()
    {
        Assert.Equal(
            "T7UI squad-condition full headers stopped: squad-headers-walk stopped after repeated errors; 6 headers back to the game's text; the cells go on",
            SquadHeaderLines.Stopped("squad-headers-walk", 6, 0));
        Assert.EndsWith("the cells go on; 2 failed", SquadHeaderLines.Stopped("squad-headers-apply", 1, 2));
    }

    [Fact]
    [Trait("req", "REQ-SQUAD-05")]
    public void TheKeptLinesNameTheColumn()
    {
        Assert.Equal(
            "T7UI squad-condition full header kept: text id 13712 for Squad column condition-icon has no translated text",
            SquadHeaderLines.NameMissing(SquadTableKind.Squad, "condition-icon", 13712));
        Assert.Equal(
            "T7UI squad-condition full header kept: Tactics column sharpness had no header text or cell template after 300 frames",
            SquadHeaderLines.NotReady(SquadTableKind.Tactics, "sharpness", 300));
    }

    [Fact]
    [Trait("req", "REQ-CORE-08")]
    public void TheLimitLinesGiveTheLimit()
    {
        Assert.Equal(
            "T7UI squad-condition full headers table limit reached: 32 live squad and tactics tables; further tables keep the game's headers",
            SquadHeaderLines.TablesFull(32));
        Assert.Equal(
            "T7UI squad-condition full headers limit reached: 256 headers; further headers keep the game's text",
            SquadHeaderLines.HeadersFull(256));
    }

    [Fact]
    [Trait("req", "REQ-CORE-06")]
    public void GameTextsStayOnOneBoundedLine()
    {
        string longName = new('x', 200);
        string line = SquadHeaderLines.Applied(SquadTableKind.Squad, "a\nb", "c\td", 1, longName, "e\r\nf");

        Assert.DoesNotContain('\n', line);
        Assert.DoesNotContain('\r', line);
        Assert.DoesNotContain('\t', line);
        Assert.Contains("column a b (cell c d)", line);
        Assert.Contains(new string('x', 77) + "...", line);
        Assert.DoesNotContain(new string('x', 78), line);
    }

    [Fact]
    [Trait("req", "REQ-CORE-06")]
    public void NumbersAreWrittenTheSameInEveryCulture()
    {
        CultureInfo before = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("de-DE");
            Assert.Equal(
                "T7UI squad-condition full headers limit reached: 1000 headers; further headers keep the game's text",
                SquadHeaderLines.HeadersFull(1000));
            Assert.Contains("text id 26889", SquadHeaderLines.NameMissing(SquadTableKind.Tactics, "condition", 26889));
        }
        finally
        {
            CultureInfo.CurrentCulture = before;
        }
    }
}
