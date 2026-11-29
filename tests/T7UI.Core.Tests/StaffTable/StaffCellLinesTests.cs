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
    [Trait("req", "REQ-CORE-03")]
    public void AFailedTableWalkNamesTheTableAndTheErrorAndSaysTheOthersWereWalked()
    {
        string line = StaffCellLines.TableWalkFailed("staff-numbers", "stafftable", "NullReferenceException");

        Assert.Equal("T7UI staff-numbers could not walk table stafftable (NullReferenceException); the other tables were walked and its cells change at their next build", line);
    }

    [Fact]
    [Trait("req", "REQ-CORE-03")]
    public void AFailedTableWalkWithoutNamesStaysOnOneLine()
    {
        string line = StaffCellLines.TableWalkFailed("staff-search", null, "Bad\nError");

        Assert.Equal("T7UI staff-search could not walk table (unnamed) (Bad Error); the other tables were walked and its cells change at their next build", line);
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
            "T7UI staff-cells debug: the first switch-off reached 300 table cells through the columns and 120 through the rows",
            StaffCellLines.RestoreRoutes(300, 120));
    }

    [Fact]
    [Trait("req", "REQ-REL-06")]
    public void TheRestoreRoutesLineTakesTheSingularForOneCell()
    {
        Assert.Equal(
            "T7UI staff-cells debug: the first switch-off reached 1 table cell through the columns and 1 through the rows",
            StaffCellLines.RestoreRoutes(1, 1));
    }

    [Fact]
    [Trait("req", "REQ-SET-05")]
    public void FactsAreDebugLinesOnOneLine()
    {
        string line = StaffCellLines.Fact("the first value a T7UI cell received was SignedWhole\nsecond line");

        Assert.Equal("T7UI staff-cells debug: the first value a T7UI cell received was SignedWhole second line", line);
        Assert.StartsWith(DebugLines.Prefix(StaffCellLines.EngineId), line);
    }

    [Fact]
    [Trait("req", "REQ-SET-05")]
    public void TheTableLineNamesTheScreenOnlyWhenGiven()
    {
        string plain = StaffCellLines.AppliedTable("staff-numbers", "StaffContractsTable", "PersonList", "NonPlayerTableFactory", 9);
        string withScreen = StaffCellLines.AppliedTable("staff-numbers", "StaffContractsTable", "PersonList", "NonPlayerTableFactory", 9, "ClubStaff");

        Assert.DoesNotContain("screen", plain);
        Assert.Equal(plain + ", screen ClubStaff", withScreen);
        Assert.Equal(plain, StaffCellLines.AppliedTable("staff-numbers", "StaffContractsTable", "PersonList", "NonPlayerTableFactory", 9, string.Empty));
    }

    [Fact]
    [Trait("req", "REQ-SET-04")]
    public void TheScreenLinesSayWhatChanged()
    {
        Assert.Equal(
            "T7UI staff-numbers screen StaffProfile switched off live: 12 cells restored",
            StaffCellLines.ScreenSwitched("staff-numbers", "StaffProfile", on: false, 12));
        Assert.Equal(
            "T7UI staff-numbers screen ClubStaff switched on live: 40 cells",
            StaffCellLines.ScreenSwitched("staff-numbers", "ClubStaff", on: true, 40));
        Assert.Equal(
            "T7UI staff-search screen StaffSearch switched off live: 1 cell restored",
            StaffCellLines.ScreenSwitched("staff-search", "StaffSearch", on: false, 1));
        Assert.Equal(
            "T7UI staff-numbers screen StaffRecruitment switched on live: 0 cells",
            StaffCellLines.ScreenSwitched("staff-numbers", "StaffRecruitment", on: true, 0));
    }

    [Fact]
    [Trait("req", "REQ-COL-02")]
    public void TheColourLineCountsTheRecolouredNumbers()
    {
        Assert.Equal("T7UI staff-cells colours updated: 37 shown numbers recoloured", StaffCellLines.ColoursUpdated(37));
        Assert.Equal("T7UI staff-cells colours updated: 1 shown number recoloured", StaffCellLines.ColoursUpdated(1));
        Assert.Equal("T7UI staff-cells colours updated: 0 shown numbers recoloured", StaffCellLines.ColoursUpdated(0));
    }

    [Fact]
    [Trait("req", "REQ-COL-02")]
    public void TheColourLimitLineNamesTheCap()
    {
        Assert.Equal(
            "T7UI staff-cells colour limit reached: 16384 coloured numbers at once; further numbers keep the game's colour",
            StaffCellLines.ColourLinksFull(16384));
    }

    [Fact]
    [Trait("req", "REQ-CORE-05")]
    public void AnUnreadableWordCollectionIsAPlainWarning()
    {
        string line = StaffCellLines.WordCollectionUnreadable("NullReferenceException: Object reference not set\nat X");

        Assert.Equal("T7UI staff-cells word collection could not be read: NullReferenceException: Object reference not set at X", line);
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
