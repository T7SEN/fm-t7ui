// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core;

using Xunit;

namespace T7UI.Core.Tests;

public sealed class DebugLinesTests
{
    [Fact]
    [Trait("req", "REQ-SET-05")]
    public void EveryLineStartsWithTheFeatureAndDebug()
    {
        Assert.Equal("T7UI squad-condition debug: ", DebugLines.Prefix("squad-condition"));
        Assert.StartsWith("T7UI jadedness debug: ", DebugLines.HealthChanged("jadedness", "off", null), StringComparison.Ordinal);
        Assert.StartsWith("T7UI squad-cells debug: ", DebugLines.Counts("squad-cells"), StringComparison.Ordinal);
    }

    [Fact]
    [Trait("req", "REQ-SET-05")]
    public void GuardDetailKeepsTheFullTextOnLinesOfItsOwn()
    {
        string line = DebugLines.GuardDetail("squad-condition", 2, 3, "System.InvalidOperationException: T7UI test throw\r\n   at T7UI.Guard.SafeHook.Run()\r\n");

        Assert.Equal(
            "T7UI squad-condition debug: error 2 of 3, full text:\nSystem.InvalidOperationException: T7UI test throw\n   at T7UI.Guard.SafeHook.Run()",
            line);
    }

    [Fact]
    [Trait("req", "REQ-SET-05")]
    public void GuardDetailCapsTheFullText()
    {
        string header = "T7UI badge debug: error 1 of 3, full text:\n";

        string line = DebugLines.GuardDetail("badge", 1, 3, new string('x', 10000));

        Assert.Equal(header.Length + DebugLines.MaxFullText, line.Length);
        Assert.EndsWith("...", line, StringComparison.Ordinal);
    }

    [Fact]
    [Trait("req", "REQ-SET-05")]
    public void GuardDetailWithNoTextEndsAfterTheHeader()
    {
        Assert.Equal("T7UI badge debug: error 3 of 3, full text:\n", DebugLines.GuardDetail("badge", 3, 3, null));
    }

    [Fact]
    [Trait("req", "REQ-SET-05")]
    public void InstallDetailKeepsTheFullText()
    {
        Assert.Equal(
            "T7UI match-tiles debug: install failed, full text:\nSystem.MissingMethodException: X\n   at Y",
            DebugLines.InstallDetail("match-tiles", "System.MissingMethodException: X\r\n   at Y"));
    }

    [Fact]
    [Trait("req", "REQ-SET-05")]
    public void HealthChangedAddsTheReasonWhenThereIsOne()
    {
        Assert.Equal("T7UI jadedness debug: health now off", DebugLines.HealthChanged("jadedness", "off", null));
        Assert.Equal("T7UI jadedness debug: health now OK", DebugLines.HealthChanged("jadedness", "OK", "  "));
        Assert.Equal(
            "T7UI jadedness debug: health now disabled: InvalidOperationException: T7UI test throw",
            DebugLines.HealthChanged("jadedness", "disabled", "InvalidOperationException:\nT7UI test throw"));
    }

    [Fact]
    [Trait("req", "REQ-SET-05")]
    public void TableIgnoredCutsTheListPath()
    {
        Assert.Equal("T7UI squad-cells debug: table ignored, list team.FilteredPlayers", DebugLines.TableIgnored("squad-cells", "team.FilteredPlayers"));

        string line = DebugLines.TableIgnored("squad-cells", new string('p', 200));

        Assert.Equal("T7UI squad-cells debug: table ignored, list ".Length + DebugLines.MaxPath, line.Length);
    }

    [Fact]
    [Trait("req", "REQ-SET-05")]
    public void CountsListsThePairsInOrder()
    {
        Assert.Equal(
            "T7UI squad-cells debug: counts: tables 3, ignored 1, cells failed 0",
            DebugLines.Counts("squad-cells", ("tables", 3), ("ignored", 1), ("cells failed", 0)));
    }

    [Fact]
    [Trait("req", "REQ-SET-05")]
    public void CountsWithNoPairsSaysNone()
    {
        Assert.Equal("T7UI merged-technicals debug: counts: none", DebugLines.Counts("merged-technicals"));
        Assert.Equal("T7UI merged-technicals debug: counts: none", DebugLines.Counts("merged-technicals", null!));
    }

    [Fact]
    [Trait("req", "REQ-SET-05")]
    public void CaughtNamesTheSiteAndStaysOnOneLine()
    {
        Assert.Equal(
            "T7UI squad-cells debug: WalkPanels caught NullReferenceException: Object reference not set",
            DebugLines.Caught("squad-cells", "WalkPanels", "NullReferenceException", "Object reference\r\nnot set"));
    }

    [Fact]
    [Trait("req", "REQ-SET-05")]
    public void FactIsOneBoundedLine()
    {
        Assert.Equal("T7UI match-tiles debug: tile size 64 by 32", DebugLines.Fact("match-tiles", "tile size\n64 by 32"));

        string line = DebugLines.Fact("match-tiles", new string('f', 2000));

        Assert.Equal("T7UI match-tiles debug: ".Length + DebugLines.MaxFact, line.Length);
    }
}
