// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core.StaffTable;

using Xunit;

namespace T7UI.Core.Tests.StaffTable;

public sealed class StaffCellLinesTests
{
    [Fact]
    [Trait("req", "REQ-STAFF-04")]
    public void TheTableLineNamesTheTableListFactoryAndColumns()
    {
        string line = StaffCellLines.AppliedTable("staff-search", "nonplayertable", "personsearch.PersonList", "NonPlayerTableFactory", 9);

        Assert.Equal("T7UI staff-search applied: table nonplayertable on personsearch.PersonList (NonPlayerTableFactory, 9 staff columns)", line);
    }

    [Fact]
    [Trait("req", "REQ-STAFF-03")]
    public void MissingTableFactsAreNamedPlainly()
    {
        string line = StaffCellLines.AppliedTable("staff-numbers", null, "", null, 1);

        Assert.Equal("T7UI staff-numbers applied: table (unnamed) on (no list) (unknown factory, 1 staff column)", line);
    }

    [Fact]
    [Trait("req", "REQ-STAFF-01")]
    public void ThePlaceLineNamesThePlace()
    {
        Assert.Equal("T7UI staff-numbers applied: profile cells", StaffCellLines.AppliedPlace("staff-numbers", "profile cells"));
    }

    [Fact]
    [Trait("req", "REQ-CORE-05")]
    public void ASkippedPlaceGivesItsReason()
    {
        string line = StaffCellLines.PlaceSkipped("staff-numbers", "scout assignment cells", "SI.VisualScripting.AssetReferenceVisualArg not found");

        Assert.Equal("T7UI staff-numbers place skipped: scout assignment cells (SI.VisualScripting.AssetReferenceVisualArg not found)", line);
    }

    [Fact]
    [Trait("req", "REQ-STAFF-06")]
    public void TheRouteLineCountsBothRoutes()
    {
        Assert.Equal(
            "T7UI staff-cells fact: the first switch-off reached 300 table cells through the columns and 120 through the rows",
            StaffCellLines.RestoreRoutes(300, 120));
    }

    [Fact]
    [Trait("req", "REQ-CORE-06")]
    public void TheInstalledLineSaysWhichOptionalPlacesRun()
    {
        string line = StaffCellLines.Installed(dataTables: true, scoutCells: false);

        Assert.StartsWith("T7UI staff-cells installed: ", line);
        Assert.EndsWith("data-table cells on, scout cells off", line);
    }

    [Fact]
    [Trait("req", "REQ-CORE-06")]
    public void LinesStayOnOneLine()
    {
        string line = StaffCellLines.AppliedTable("staff-search", "a\nb", "x\ty", "f\r\ng", 2);

        Assert.DoesNotContain('\n', line);
        Assert.DoesNotContain('\r', line);
        Assert.DoesNotContain('\t', line);
    }
}
