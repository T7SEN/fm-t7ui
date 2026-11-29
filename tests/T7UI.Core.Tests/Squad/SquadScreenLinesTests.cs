// SPDX-License-Identifier: GPL-3.0-only
using System.Globalization;

using T7UI.Core.Settings;
using T7UI.Core.Squad;

using Xunit;

namespace T7UI.Core.Tests.Squad;

public sealed class SquadScreenLinesTests
{
    [Fact]
    [Trait("req", "REQ-SET-04")]
    public void TheCellLinesNameTheFeatureTheScreenKeyAndTheCount()
    {
        Assert.Equal(
            "T7UI jadedness screen TacticsTable switched off live: 18 cells restored",
            SquadScreenLines.CellsOff(SquadFeatures.JadednessId, Screen.TacticsTable, 18, 0));
        Assert.Equal(
            "T7UI squad-condition screen SquadTable switched on live: 72 cells",
            SquadScreenLines.CellsOn(SquadFeatures.ConditionId, Screen.SquadTable, 72, 0));
    }

    [Fact]
    [Trait("req", "REQ-SET-04")]
    public void TheHeaderLinesCountFullHeaders()
    {
        Assert.Equal(
            "T7UI squad-condition screen SquadTable switched off live: 4 full headers restored",
            SquadScreenLines.HeadersOff(SquadFeatures.ConditionId, Screen.SquadTable, 4, 0));
        Assert.Equal(
            "T7UI squad-condition screen TacticsTable switched on live: 3 full headers",
            SquadScreenLines.HeadersOn(SquadFeatures.ConditionId, Screen.TacticsTable, 3, 0));
    }

    [Fact]
    [Trait("req", "REQ-CORE-03")]
    public void FailuresAreAddedOnlyWhenThereAreSome()
    {
        Assert.Equal(
            "T7UI jadedness screen SquadTable switched on live: 0 cells; 2 failed",
            SquadScreenLines.CellsOn(SquadFeatures.JadednessId, Screen.SquadTable, 0, 2));
        Assert.Equal(
            "T7UI squad-condition screen TacticsTable switched off live: 1 full header restored; 1 failed",
            SquadScreenLines.HeadersOff(SquadFeatures.ConditionId, Screen.TacticsTable, 1, 1));
    }

    [Fact]
    [Trait("req", "REQ-REL-06")]
    public void ACountOfOneTakesTheSingular()
    {
        Assert.Equal(
            "T7UI jadedness screen SquadTable switched off live: 1 cell restored",
            SquadScreenLines.CellsOff(SquadFeatures.JadednessId, Screen.SquadTable, 1, 0));
        Assert.Equal(
            "T7UI jadedness screen SquadTable switched on live: 1 cell",
            SquadScreenLines.CellsOn(SquadFeatures.JadednessId, Screen.SquadTable, 1, 0));
        Assert.Equal(
            "T7UI squad-condition screen SquadTable switched on live: 1 full header",
            SquadScreenLines.HeadersOn(SquadFeatures.ConditionId, Screen.SquadTable, 1, 0));
    }

    [Fact]
    [Trait("req", "REQ-SET-04")]
    public void NumbersAreWrittenTheSameInEveryCulture()
    {
        CultureInfo before = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("ar-SA");
            Assert.Equal(
                "T7UI jadedness screen SquadTable switched off live: 1234 cells restored; 5 failed",
                SquadScreenLines.CellsOff(SquadFeatures.JadednessId, Screen.SquadTable, 1234, 5));
        }
        finally
        {
            CultureInfo.CurrentCulture = before;
        }
    }

    [Fact]
    [Trait("req", "REQ-SET-04")]
    public void AnUnknownScreenIsRefused()
    {
        _ = Assert.Throws<ArgumentOutOfRangeException>(() => SquadScreenLines.CellsOn(SquadFeatures.ConditionId, (Screen)99, 1, 0));
    }
}
