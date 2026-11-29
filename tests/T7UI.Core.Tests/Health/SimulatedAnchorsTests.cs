// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core.Health;

using Xunit;

namespace T7UI.Core.Tests.Health;

public sealed class SimulatedAnchorsTests
{
    private static readonly string[] MatchTilesThenStaffSearch = { "match-tiles", "staff-search" };
    private static readonly string[] StaffSearchThenMatchTiles = { "staff-search", "match-tiles" };
    private static readonly string[] StaffSearchOnly = { "staff-search" };
    private static readonly string[] BadgeOnly = { "badge" };
    private static readonly string[] UnknownNames = { "x", "y", "StaffSearch" };

    [Theory]
    [Trait("req", "REQ-SET-06")]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void AnEmptySettingListsNothing(string? setting)
    {
        SimulatedAnchors parsed = SimulatedAnchors.Parse(setting);

        Assert.Same(SimulatedAnchors.None, parsed);
        Assert.False(parsed.Any);
        Assert.Empty(parsed.Ids);
        Assert.Empty(parsed.Unknown);
        Assert.Null(parsed.UnknownLine());
    }

    [Fact]
    [Trait("req", "REQ-CORE-05")]
    public void IdsAreTrimmedAndKeepTheirOrder()
    {
        SimulatedAnchors parsed = SimulatedAnchors.Parse(" match-tiles ,staff-search");

        Assert.True(parsed.Any);
        Assert.Equal(MatchTilesThenStaffSearch, parsed.Ids);
        Assert.Empty(parsed.Unknown);
        Assert.Null(parsed.UnknownLine());
    }

    [Theory]
    [Trait("req", "REQ-CORE-05")]
    [InlineData("staff-numbers")]
    [InlineData("staff-search")]
    [InlineData("squad-condition")]
    [InlineData("jadedness")]
    [InlineData("merged-technicals")]
    [InlineData("match-tiles")]
    public void EveryUserFeatureCanBeListed(string id)
    {
        Assert.Equal(new[] { id }, SimulatedAnchors.Parse(id).Ids);
    }

    [Fact]
    [Trait("req", "REQ-CORE-05")]
    public void IdsMatchWithoutRegardToCaseAndTakeTheCataloguesSpelling()
    {
        SimulatedAnchors parsed = SimulatedAnchors.Parse("Staff-Search, MATCH-TILES");

        Assert.Equal(StaffSearchThenMatchTiles, parsed.Ids);
    }

    [Fact]
    [Trait("req", "REQ-CORE-05")]
    public void RepeatedIdsCountOnce()
    {
        SimulatedAnchors parsed = SimulatedAnchors.Parse("match-tiles, staff-search, Match-Tiles, match-tiles");

        Assert.Equal(MatchTilesThenStaffSearch, parsed.Ids);
    }

    [Fact]
    [Trait("req", "REQ-CORE-05")]
    public void EmptyNamesAreSkipped()
    {
        SimulatedAnchors parsed = SimulatedAnchors.Parse(",, staff-search ,,");

        Assert.Equal(StaffSearchOnly, parsed.Ids);
        Assert.Empty(parsed.Unknown);
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-02")]
    public void TheBadgeCannotBeListed()
    {
        SimulatedAnchors parsed = SimulatedAnchors.Parse("badge, Badge");

        Assert.False(parsed.Any);
        Assert.Equal(BadgeOnly, parsed.Unknown);
        Assert.Equal("T7UI dev: SimulateMissingAnchors ignores unknown feature ids: badge", parsed.UnknownLine());
    }

    [Fact]
    [Trait("req", "REQ-CORE-05")]
    public void UnknownNamesAreReturnedOnceInOrderForOneWarning()
    {
        SimulatedAnchors parsed = SimulatedAnchors.Parse("x, staff-search, y, X, StaffSearch");

        Assert.Equal(StaffSearchOnly, parsed.Ids);
        Assert.Equal(UnknownNames, parsed.Unknown);
        Assert.Equal("T7UI dev: SimulateMissingAnchors ignores unknown feature ids: x, y, StaffSearch", parsed.UnknownLine());
    }

    [Fact]
    [Trait("req", "REQ-CORE-05")]
    public void TheWarningStaysOneBoundedLine()
    {
        string setting = "line\nbreak, " + new string('z', 1000);

        string? line = SimulatedAnchors.Parse(setting).UnknownLine();

        Assert.NotNull(line);
        Assert.StartsWith("T7UI dev: SimulateMissingAnchors ignores unknown feature ids: line break, zzz", line, StringComparison.Ordinal);
        Assert.DoesNotContain("\n", line, StringComparison.Ordinal);
        Assert.True(line.Length <= "T7UI dev: SimulateMissingAnchors ignores unknown feature ids: ".Length + LogText.DefaultMaxLength);
        Assert.EndsWith("...", line, StringComparison.Ordinal);
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-01")]
    public void TheReasonSaysItIsSimulated()
    {
        Assert.Contains("simulated", SimulatedAnchors.Reason, StringComparison.Ordinal);
        Assert.Equal("anchors not found (simulated by Dev.SimulateMissingAnchors)", SimulatedAnchors.Reason);
        Assert.Equal(SimulatedAnchors.Reason, LogText.OneLine(SimulatedAnchors.Reason));
    }

    [Fact]
    [Trait("req", "REQ-CORE-05")]
    public void TheListsCannotBeChangedThroughACast()
    {
        SimulatedAnchors parsed = SimulatedAnchors.Parse("staff-search, x");

        _ = Assert.Throws<NotSupportedException>(() => ((IList<string>)parsed.Ids).Add("match-tiles"));
        _ = Assert.Throws<NotSupportedException>(() => ((IList<string>)parsed.Unknown).Add("y"));
    }
}
