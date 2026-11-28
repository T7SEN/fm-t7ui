// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core.MergedTechnicals;
using T7UI.Core.Settings;

using Xunit;

namespace T7UI.Core.Tests.MergedTechnicals;

public sealed class MergeHostsTests
{
    private static readonly string?[] TooltipOnly = { MergeHosts.FloatingElement };
    private static readonly string?[] ReportOnly = { "PlayerReport" };

    [Theory]
    [Trait("req", "REQ-SET-04")]
    [InlineData("FloatingElement")]
    [InlineData("floating-element-root")]
    public void TheFloatingElementNamesMarkTheTooltip(string name)
    {
        Assert.True(MergeHosts.IsTooltipHost(name));
    }

    [Theory]
    [Trait("req", "REQ-SET-04")]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("#FloatingElement")]
    [InlineData("floatingelement")]
    [InlineData("FLOATING-ELEMENT-ROOT")]
    [InlineData("PlayerReport")]
    [InlineData("FloatingElementFrame")]
    public void OtherNamesDoNotMarkTheTooltip(string? name)
    {
        Assert.False(MergeHosts.IsTooltipHost(name));
    }

    [Fact]
    [Trait("req", "REQ-SET-04")]
    public void TheTacticsTooltipChainIsThePlayerTooltip()
    {
        // The chain read in game on the Tactics screen, nearest ancestor first.
        string?[] names = { "Technicalk", null, "sitooltip", null, "floating-element-root", "FloatingElement", null };

        Assert.Equal(Screen.PlayerTooltip, MergeHosts.ScreenOf(names));
    }

    [Fact]
    [Trait("req", "REQ-SET-04")]
    public void TheProfileChainIsThePlayerProfile()
    {
        string?[] names = { "TechList", "Technical", "PlayerAttributesBlock", "PlayerReport", null };

        Assert.Equal(Screen.PlayerProfile, MergeHosts.ScreenOf(names));
    }

    [Fact]
    [Trait("req", "REQ-SET-04")]
    public void AnEmptyOrMissingChainIsThePlayerProfile()
    {
        Assert.Equal(Screen.PlayerProfile, MergeHosts.ScreenOf(Array.Empty<string?>()));
        Assert.Equal(Screen.PlayerProfile, MergeHosts.ScreenOf(null));
    }

    [Fact]
    [Trait("req", "REQ-PERF-01")]
    public void AHostBeyondTheDepthLimitIsNotRead()
    {
        string?[] names = new string?[MergeHosts.MaxDepth + 1];
        names[MergeHosts.MaxDepth] = MergeHosts.FloatingElement;

        Assert.Equal(Screen.PlayerProfile, MergeHosts.ScreenOf(names));

        names[MergeHosts.MaxDepth - 1] = MergeHosts.FloatingRoot;
        Assert.Equal(Screen.PlayerTooltip, MergeHosts.ScreenOf(names));
    }

    [Fact]
    [Trait("req", "REQ-SET-04")]
    public void TheWalkResultIsOneOfTheTwoMergedScreens()
    {
        Assert.Equal(new[] { Screen.PlayerProfile, Screen.PlayerTooltip }, ScreenCatalogue.ScreensFor(MergedLines.FeatureId));
        Assert.Contains(MergeHosts.ScreenOf(TooltipOnly), ScreenCatalogue.ScreensFor(MergedLines.FeatureId));
        Assert.Contains(MergeHosts.ScreenOf(ReportOnly), ScreenCatalogue.ScreensFor(MergedLines.FeatureId));
    }

    [Fact]
    [Trait("req", "REQ-SET-04")]
    public void AFullSizeBufferWithAShortChainReadsTheNamesItHolds()
    {
        // The plugin's shape: a buffer of MaxDepth slots, filled nearest first, the rest null.
        string?[] tooltip = new string?[MergeHosts.MaxDepth];
        tooltip[0] = "Technicalk";
        tooltip[1] = "sitooltip";
        tooltip[2] = MergeHosts.FloatingRoot;

        string?[] profile = new string?[MergeHosts.MaxDepth];
        profile[0] = "TechList";
        profile[1] = "PlayerReport";

        Assert.Equal(Screen.PlayerTooltip, MergeHosts.ScreenOf(tooltip));
        Assert.Equal(Screen.PlayerProfile, MergeHosts.ScreenOf(profile));
        Assert.Equal(Screen.PlayerProfile, MergeHosts.ScreenOf(new string?[MergeHosts.MaxDepth]));
    }

    [Fact]
    [Trait("req", "REQ-SET-04")]
    public void TheHostNearestTheListIsFoundAsWellAsTheFarthest()
    {
        string?[] nearest = new string?[MergeHosts.MaxDepth];
        nearest[0] = MergeHosts.FloatingElement;

        string?[] farthest = new string?[MergeHosts.MaxDepth];
        for (int i = 0; i < farthest.Length; i++)
        {
            farthest[i] = "Panel" + i.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }

        farthest[MergeHosts.MaxDepth - 1] = MergeHosts.FloatingElement;

        Assert.Equal(Screen.PlayerTooltip, MergeHosts.ScreenOf(nearest));
        Assert.Equal(Screen.PlayerTooltip, MergeHosts.ScreenOf(farthest));
    }
}
