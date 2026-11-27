// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core.Squad;

using Xunit;

namespace T7UI.Core.Tests.Squad;

public sealed class SquadColumnsTests
{
    public static TheoryData<SquadTableKind, string, string, SquadCellKind> ChangedColumns { get; } = new()
    {
        { SquadTableKind.Squad, "condition-icon", "PlayerConditionIconCell", SquadCellKind.Condition },
        { SquadTableKind.Squad, "condition-icon-large", "PlayerConditionIconCell", SquadCellKind.Condition },
        { SquadTableKind.Squad, "match-sharpness", "PlayerSharpnessCell", SquadCellKind.Sharpness },
        { SquadTableKind.Squad, "match-sharpness-large", "PlayerSharpnessCell", SquadCellKind.Sharpness },
        { SquadTableKind.Squad, "fatigue-icon", "PlayerFatigueIconCell", SquadCellKind.Fatigue },
        { SquadTableKind.Squad, "fatigue-icon-large", "PlayerFatigueIconCell", SquadCellKind.Fatigue },
        { SquadTableKind.Squad, "morale-icon-only", "PlayerMoraleCellNoText", SquadCellKind.MoraleWord },
        { SquadTableKind.Squad, "morale", "PlayerMoraleCell", SquadCellKind.MoraleIcon },
        { SquadTableKind.Tactics, "condition", "PlayerConditionCell", SquadCellKind.Condition },
        { SquadTableKind.Tactics, "condition-icon", "PlayerConditionIconCell", SquadCellKind.Condition },
        { SquadTableKind.Tactics, "sharpness", "PlayerSharpnessCell", SquadCellKind.Sharpness },
        { SquadTableKind.Tactics, "match-sharpness", "PlayerSharpnessCell", SquadCellKind.Sharpness },
        { SquadTableKind.Tactics, "fatigue-icon", "PlayerFatigueIconCell", SquadCellKind.Fatigue },
        { SquadTableKind.Tactics, "morale-icon-only", "PlayerMoraleCellNoText", SquadCellKind.MoraleWord },
        { SquadTableKind.Tactics, "morale", "PlayerMoraleCell", SquadCellKind.MoraleIcon },
    };

    public static TheoryData<SquadTableKind, string?, string?> UntouchedColumns { get; } = new()
    {
        // In-match cells keep the game's display.
        { SquadTableKind.Tactics, "condition", "PlayerConditionCellInMatch" },
        { SquadTableKind.Tactics, "sharpness", "PlayerSharpnessCellInMatch" },
        { SquadTableKind.Tactics, "condition-in-match", "PlayerConditionCell" },
        { SquadTableKind.Tactics, "sharpness-in-match", "PlayerSharpnessCell" },

        // A Morale column with the other Morale cell.
        { SquadTableKind.Squad, "morale", "PlayerMoraleCellNoText" },
        { SquadTableKind.Tactics, "morale-icon-only", "PlayerMoraleCell" },

        // A known column with another cell, or a column of the other table.
        { SquadTableKind.Squad, "condition-icon", "PlayerConditionCell" },
        { SquadTableKind.Squad, "condition", "PlayerConditionCell" },
        { SquadTableKind.Squad, "sharpness", "PlayerSharpnessCell" },
        { SquadTableKind.Tactics, "condition-icon-large", "PlayerConditionIconCell" },
        { SquadTableKind.Tactics, "match-sharpness-large", "PlayerSharpnessCell" },
        { SquadTableKind.Tactics, "fatigue-icon-large", "PlayerFatigueIconCell" },
        { SquadTableKind.Squad, "fatigue-large", "StandardLabelCell" },
        { SquadTableKind.Squad, "fatigue-icon", "StandardLabelCell" },

        // Column ids and template names compare ordinally.
        { SquadTableKind.Squad, "Condition-Icon", "PlayerConditionIconCell" },
        { SquadTableKind.Squad, "condition-icon", "playerconditioniconcell" },
        { SquadTableKind.Squad, " condition-icon", "PlayerConditionIconCell" },

        // Nulls and empties.
        { SquadTableKind.Squad, "condition-icon", null },
        { SquadTableKind.Squad, null, "PlayerConditionIconCell" },
        { SquadTableKind.Tactics, null, null },
        { SquadTableKind.Squad, string.Empty, string.Empty },
        { SquadTableKind.Tactics, "name", "PlayerCell" },
    };

    [Theory]
    [Trait("req", "REQ-SQUAD-01")]
    [InlineData("team.FilteredPlayers", SquadTableKind.Squad)]
    [InlineData("TEAM.FILTEREDPLAYERS", SquadTableKind.Squad)]
    [InlineData("team.filteredplayers", SquadTableKind.Squad)]
    [InlineData("Tactic.FilteredPlayers", SquadTableKind.Tactics)]
    [InlineData("tactic.filteredplayers", SquadTableKind.Tactics)]
    [InlineData("TACTIC.FILTEREDPLAYERS", SquadTableKind.Tactics)]
    public void TheListPathNamesTheTableIgnoringCase(string path, SquadTableKind expected)
    {
        Assert.Equal(expected, SquadColumns.TableKindOf(path));
    }

    [Theory]
    [Trait("req", "REQ-SQUAD-01")]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("Tactic.TeamSelectionFilteredPlayers")]
    [InlineData("tactic.FirstTeamPlayers")]
    [InlineData("team.FilteredPlayers ")]
    [InlineData("FilteredPlayers")]
    [InlineData("selectedPlayers")]
    public void AnyOtherListPathIsNoSquadTable(string? path)
    {
        Assert.Equal(SquadTableKind.None, SquadColumns.TableKindOf(path));
    }

    [Theory]
    [Trait("req", "REQ-SQUAD-01")]
    [Trait("req", "REQ-SQUAD-02")]
    [Trait("req", "REQ-SQUAD-04")]
    [Trait("req", "REQ-SQUAD-06")]
    [MemberData(nameof(ChangedColumns))]
    public void EachListedColumnAndCellGetsItsKind(SquadTableKind table, string columnId, string cellTemplate, SquadCellKind expected)
    {
        Assert.Equal(expected, SquadColumns.CellKindOf(table, columnId, cellTemplate));
    }

    [Theory]
    [Trait("req", "REQ-SQUAD-01")]
    [MemberData(nameof(UntouchedColumns))]
    public void AnyOtherColumnAndCellIsLeftAlone(SquadTableKind table, string? columnId, string? cellTemplate)
    {
        Assert.Equal(SquadCellKind.None, SquadColumns.CellKindOf(table, columnId, cellTemplate));
    }

    [Theory]
    [Trait("req", "REQ-SQUAD-01")]
    [MemberData(nameof(ChangedColumns))]
    public void NoColumnIsChangedInATableOfKindNone(SquadTableKind table, string columnId, string cellTemplate, SquadCellKind expected)
    {
        _ = table;
        _ = expected;

        Assert.Equal(SquadCellKind.None, SquadColumns.CellKindOf(SquadTableKind.None, columnId, cellTemplate));
    }

    [Theory]
    [Trait("req", "REQ-SQUAD-01")]
    [InlineData(SquadCellKind.Condition, SquadFeature.Condition)]
    [InlineData(SquadCellKind.Sharpness, SquadFeature.Condition)]
    [InlineData(SquadCellKind.MoraleWord, SquadFeature.Condition)]
    [InlineData(SquadCellKind.MoraleIcon, SquadFeature.Condition)]
    [InlineData(SquadCellKind.Fatigue, SquadFeature.Jadedness)]
    public void EachKindBelongsToItsFeature(SquadCellKind kind, SquadFeature expected)
    {
        Assert.Equal(expected, SquadColumns.FeatureOf(kind));
    }

    [Fact]
    [Trait("req", "REQ-SQUAD-01")]
    public void KindNoneHasNoFeature()
    {
        _ = Assert.Throws<ArgumentOutOfRangeException>(() => SquadColumns.FeatureOf(SquadCellKind.None));
        _ = Assert.Throws<ArgumentOutOfRangeException>(() => SquadColumns.FeatureOf((SquadCellKind)99));
    }

    [Theory]
    [Trait("req", "REQ-SQUAD-01")]
    [InlineData(SquadCellKind.Condition, "player.Condition")]
    [InlineData(SquadCellKind.Sharpness, "binding.Sharpness")]
    [InlineData(SquadCellKind.Fatigue, "binding")]
    [InlineData(SquadCellKind.MoraleWord, "binding.MoraleString")]
    [InlineData(SquadCellKind.MoraleIcon, "binding.MoraleString")]
    public void EachKindBindsThePathOfTheGamesOwnElement(SquadCellKind kind, string expected)
    {
        Assert.Equal(expected, SquadColumns.TextPath(kind));
    }

    [Fact]
    [Trait("req", "REQ-SQUAD-01")]
    public void KindNoneHasNoTextPath()
    {
        _ = Assert.Throws<ArgumentOutOfRangeException>(() => SquadColumns.TextPath(SquadCellKind.None));
        _ = Assert.Throws<ArgumentOutOfRangeException>(() => SquadColumns.TextPath((SquadCellKind)99));
    }

    [Theory]
    [Trait("req", "REQ-SQUAD-04")]
    [InlineData(SquadCellKind.Condition, true)]
    [InlineData(SquadCellKind.Sharpness, true)]
    [InlineData(SquadCellKind.Fatigue, true)]
    [InlineData(SquadCellKind.MoraleWord, false)]
    [InlineData(SquadCellKind.MoraleIcon, false)]
    [InlineData(SquadCellKind.None, false)]
    public void OnlyTheNumberKindsHaveAValueRule(SquadCellKind kind, bool expected)
    {
        Assert.Equal(expected, SquadColumns.HasValueRule(kind));
    }

    [Theory]
    [Trait("req", "REQ-SQUAD-04")]
    [InlineData(SquadCellKind.MoraleWord, true)]
    [InlineData(SquadCellKind.MoraleIcon, true)]
    [InlineData(SquadCellKind.Condition, false)]
    [InlineData(SquadCellKind.Sharpness, false)]
    [InlineData(SquadCellKind.Fatigue, false)]
    [InlineData(SquadCellKind.None, false)]
    public void OnlyTheMoraleKindsAlwaysHideTheGamesIcon(SquadCellKind kind, bool expected)
    {
        Assert.Equal(expected, SquadColumns.HidesIconAlways(kind));
    }

    [Fact]
    [Trait("req", "REQ-PERF-01")]
    public void LookingUpAColumnAllocatesNothing()
    {
        // Warm up so the measure sees only the lookups.
        _ = SquadColumns.TableKindOf("Tactic.FilteredPlayers");
        _ = SquadColumns.CellKindOf(SquadTableKind.Tactics, "condition", "PlayerConditionCell");

        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 100; i++)
        {
            _ = SquadColumns.TableKindOf("tactic.filteredplayers");
            _ = SquadColumns.CellKindOf(SquadTableKind.Tactics, "condition", "PlayerConditionCell");
            _ = SquadColumns.CellKindOf(SquadTableKind.Squad, "fatigue-icon-large", "PlayerFatigueIconCell");
            _ = SquadColumns.CellKindOf(SquadTableKind.Squad, "name", "PlayerCell");
        }

        Assert.Equal(before, GC.GetAllocatedBytesForCurrentThread());
    }

    [Theory]
    [Trait("req", "REQ-SQUAD-01")]
    [InlineData("16f0f04a90621324cb8e16dcf53d5b90", "PlayerConditionIconCell")]
    [InlineData("4873fa63429f48944abf1edead6c87a4", "PlayerConditionCell")]
    [InlineData("975b939baf439c944abc1b0be94bfc76", "PlayerSharpnessCell")]
    [InlineData("b0a5806ef2615c8409ca74990b208f56", "PlayerFatigueIconCell")]
    [InlineData("84bb19cb8c00bea4c891811983c599eb", "PlayerMoraleCellNoText")]
    [InlineData("3f2c525b13fc1f141891bf0603e05b1d", "PlayerMoraleCell")]
    [InlineData("0b4d086f969956c4c8812728e7a7c80a", "PlayerConditionCellInMatch")]
    [InlineData("f20ba73fbe140bc4783510caf3c264d7", "PlayerSharpnessCellInMatch")]
    [InlineData("16F0F04A90621324CB8E16DCF53D5B90", "PlayerConditionIconCell")]
    public void AKnownTemplateGuidGivesItsTemplateName(string assetId, string expected)
    {
        Assert.Equal(expected, SquadColumns.TemplateOfGuid(assetId));
    }

    [Theory]
    [Trait("req", "REQ-SQUAD-01")]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("275b95704dc858346bf8acb33d0dd6ac")]
    [InlineData("16f0f04a90621324cb8e16dcf53d5b9")]
    [InlineData("PlayerConditionIconCell")]
    public void AnyOtherGuidGivesNoTemplate(string? assetId)
    {
        Assert.Null(SquadColumns.TemplateOfGuid(assetId));
    }

    [Fact]
    [Trait("req", "REQ-SQUAD-01")]
    public void TheInMatchTemplatesFromTheirGuidsChangeNothing()
    {
        Assert.Equal(SquadCellKind.None, SquadColumns.CellKindOf(SquadTableKind.Tactics, "condition", SquadColumns.TemplateOfGuid("0b4d086f969956c4c8812728e7a7c80a")));
        Assert.Equal(SquadCellKind.None, SquadColumns.CellKindOf(SquadTableKind.Tactics, "sharpness", SquadColumns.TemplateOfGuid("f20ba73fbe140bc4783510caf3c264d7")));
        Assert.Equal(SquadCellKind.Condition, SquadColumns.CellKindOf(SquadTableKind.Tactics, "condition", SquadColumns.TemplateOfGuid("4873fa63429f48944abf1edead6c87a4")));
    }
}
