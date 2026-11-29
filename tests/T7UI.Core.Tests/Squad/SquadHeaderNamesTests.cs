// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core.Squad;

using Xunit;

namespace T7UI.Core.Tests.Squad;

public sealed class SquadHeaderNamesTests
{
    public static TheoryData<SquadTableKind, string, string, int> FullNames { get; } = new()
    {
        { SquadTableKind.Squad, "condition-icon", "PlayerConditionIconCell", 26889 },
        { SquadTableKind.Squad, "condition-icon-large", "PlayerConditionIconCell", 26889 },
        { SquadTableKind.Squad, "match-sharpness", "PlayerSharpnessCell", 13710 },
        { SquadTableKind.Squad, "match-sharpness-large", "PlayerSharpnessCell", 13710 },
        { SquadTableKind.Squad, "morale-icon-only", "PlayerMoraleCellNoText", 13695 },
        { SquadTableKind.Squad, "morale", "PlayerMoraleCell", 13695 },
        { SquadTableKind.Tactics, "condition", "PlayerConditionCell", 26889 },
        { SquadTableKind.Tactics, "condition-icon", "PlayerConditionIconCell", 26889 },
        { SquadTableKind.Tactics, "sharpness", "PlayerSharpnessCell", 26856 },
        { SquadTableKind.Tactics, "match-sharpness", "PlayerSharpnessCell", 13710 },
        { SquadTableKind.Tactics, "morale-icon-only", "PlayerMoraleCellNoText", 13695 },
    };

    public static TheoryData<SquadTableKind, string?, string?> NoFullNames { get; } = new()
    {
        { SquadTableKind.Tactics, "condition", "PlayerConditionCellInMatch" },
        { SquadTableKind.Tactics, "sharpness", "PlayerSharpnessCellInMatch" },
        { SquadTableKind.Tactics, "condition-in-match", "PlayerConditionCell" },
        { SquadTableKind.Tactics, "morale", "PlayerMoraleCellNoText" },
        { SquadTableKind.Squad, "morale", "PlayerMoraleCellNoText" },
        { SquadTableKind.Squad, "morale-icon-only", "PlayerMoraleCell" },
        { SquadTableKind.Squad, "condition", "PlayerConditionCell" },
        { SquadTableKind.Tactics, "condition-icon-large", "PlayerConditionIconCell" },
        { SquadTableKind.Squad, "fatigue-large", "StandardLabelCell" },
        { SquadTableKind.Squad, "Morale", "PlayerMoraleCell" },
        { SquadTableKind.Squad, "name", "PlayerCell" },
        { SquadTableKind.Squad, "morale", null },
        { SquadTableKind.Squad, null, "PlayerMoraleCell" },
        { SquadTableKind.Tactics, null, null },
        { SquadTableKind.None, "morale", "PlayerMoraleCell" },
        { SquadTableKind.None, "condition-icon", "PlayerConditionIconCell" },
        { SquadTableKind.Squad, "fatigue-icon", "PlayerFatigueIconCell" },
        { SquadTableKind.Squad, "fatigue-icon-large", "PlayerFatigueIconCell" },
        { SquadTableKind.Tactics, "fatigue-icon", "PlayerFatigueIconCell" },
        { SquadTableKind.Tactics, "morale", "PlayerMoraleCell" },
    };

    [Theory]
    [Trait("req", "REQ-SQUAD-05")]
    [MemberData(nameof(FullNames))]
    public void EachChangedColumnHasTheMenusFullNameId(SquadTableKind table, string columnId, string cellTemplate, int expected)
    {
        Assert.Equal(expected, SquadHeaderNames.FullNameId(table, columnId, cellTemplate));
    }

    [Theory]
    [Trait("req", "REQ-SQUAD-05")]
    [MemberData(nameof(NoFullNames))]
    public void AnyOtherHeaderStaysAsTheGameShowsIt(SquadTableKind table, string? columnId, string? cellTemplate)
    {
        Assert.Null(SquadHeaderNames.FullNameId(table, columnId, cellTemplate));
    }

    [Theory]
    [Trait("req", "REQ-SQUAD-05")]
    [MemberData(nameof(FullNames))]
    public void AFullNameIsForAChangedCell(SquadTableKind table, string columnId, string cellTemplate, int expected)
    {
        _ = expected;

        // Since D-051 the `morale` column is a changed cell too (MoraleIcon), so every full name is for one.
        Assert.NotEqual(SquadCellKind.None, SquadColumns.CellKindOf(table, columnId, cellTemplate));
    }

    [Theory]
    [Trait("req", "REQ-SQUAD-05")]
    [MemberData(nameof(SquadColumnsTests.ChangedColumns), MemberType = typeof(SquadColumnsTests))]
    public void EveryChangedCellButFatigueAndTacticsMoraleHasAFullName(SquadTableKind table, string columnId, string cellTemplate, SquadCellKind kind)
    {
        int? id = SquadHeaderNames.FullNameId(table, columnId, cellTemplate);

        // The Fatigue columns belong to jadedness; the Tactics morale column's cell is shared with the in-match table.
        if (kind == SquadCellKind.Fatigue || (table == SquadTableKind.Tactics && columnId == "morale"))
        {
            Assert.Null(id);
        }
        else
        {
            Assert.NotNull(id);
        }
    }

    [Theory]
    [Trait("req", "REQ-SQUAD-05")]
    [MemberData(nameof(FullNames))]
    public void EveryFullNameColumnIsACandidate(SquadTableKind table, string columnId, string cellTemplate, int expected)
    {
        _ = cellTemplate;
        _ = expected;

        Assert.True(SquadHeaderNames.IsCandidate(table, columnId));
    }

    [Theory]
    [Trait("req", "REQ-SQUAD-05")]
    [InlineData(SquadTableKind.Squad, "fatigue-icon")]
    [InlineData(SquadTableKind.Squad, "name")]
    [InlineData(SquadTableKind.Squad, "condition")]
    [InlineData(SquadTableKind.Tactics, "morale")]
    [InlineData(SquadTableKind.Tactics, "fatigue-icon")]
    [InlineData(SquadTableKind.Tactics, "condition-icon-large")]
    [InlineData(SquadTableKind.None, "condition-icon")]
    [InlineData(SquadTableKind.Squad, null)]
    [InlineData(SquadTableKind.Squad, "Morale")]
    public void OtherColumnsAreNotCandidates(SquadTableKind table, string? columnId)
    {
        Assert.False(SquadHeaderNames.IsCandidate(table, columnId));
    }
}
