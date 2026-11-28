// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core.Health;
using T7UI.Core.Settings;

using Xunit;

namespace T7UI.Core.Tests.Settings;

public sealed class ScreenCatalogueTests
{

    private static readonly string[] ExpectedKeys =
    {
        "StaffProfile",
        "StaffSearch",
        "StaffRecruitment",
        "ClubStaff",
        "ManagerCreation",
        "SquadTable",
        "TacticsTable",
        "PlayerProfile",
        "PlayerTooltip",
        "MatchScreen",
    };

    public static TheoryData<Screen> Screens { get; } = new()
    {
        Screen.StaffProfile,
        Screen.StaffSearch,
        Screen.StaffRecruitment,
        Screen.ClubStaff,
        Screen.ManagerCreation,
        Screen.SquadTable,
        Screen.TacticsTable,
        Screen.PlayerProfile,
        Screen.PlayerTooltip,
        Screen.MatchScreen,
    };

    public static TheoryData<string, Screen[]> FeatureScreens { get; } = new()
    {
        { "staff-numbers", new[] { Screen.StaffProfile, Screen.StaffRecruitment, Screen.ClubStaff, Screen.ManagerCreation } },
        { "staff-search", new[] { Screen.StaffSearch } },
        { "squad-condition", new[] { Screen.SquadTable, Screen.TacticsTable } },
        { "jadedness", new[] { Screen.SquadTable, Screen.TacticsTable } },
        { "merged-technicals", new[] { Screen.PlayerProfile, Screen.PlayerTooltip } },
        { "match-tiles", new[] { Screen.MatchScreen } },
    };

    [Fact]
    [Trait("req", "REQ-SET-04")]
    public void TheTenScreensAreInKeyOrder()
    {
        Assert.Equal(Enum.GetValues<Screen>(), ScreenCatalogue.All);
        Assert.Equal(ExpectedKeys, ScreenCatalogue.All.Select(ScreenCatalogue.Key));
    }

    [Theory]
    [Trait("req", "REQ-SET-04")]
    [MemberData(nameof(Screens))]
    public void TheKeyIsTheMemberName(Screen screen)
    {
        Assert.Equal(screen.ToString(), ScreenCatalogue.Key(screen));
    }

    [Theory]
    [Trait("req", "REQ-SET-04")]
    [MemberData(nameof(Screens))]
    public void EachDescriptionIsOnePlainEnglishLine(Screen screen)
    {
        string text = ScreenCatalogue.Description(screen);

        Assert.False(string.IsNullOrWhiteSpace(text));
        Assert.DoesNotContain('\n', text);
        Assert.DoesNotContain((char)0x2013, text);
        Assert.DoesNotContain((char)0x2014, text);
        Assert.EndsWith(".", text, StringComparison.Ordinal);
    }

    [Theory]
    [Trait("req", "REQ-SET-04")]
    [MemberData(nameof(FeatureScreens))]
    public void EachFeatureHasItsScreens(string featureId, Screen[] screens)
    {
        Assert.NotNull(FeatureCatalogue.Find(featureId));
        Assert.Equal(screens, ScreenCatalogue.ScreensFor(featureId));
    }

    [Theory]
    [Trait("req", "REQ-SET-04")]
    [MemberData(nameof(Screens))]
    public void EveryScreenGatesAtLeastOneCatalogueFeature(Screen screen)
    {
        // A key that gates nothing would promise a switch that does nothing (D-059).
        Assert.Contains(FeatureCatalogue.Switchable, entry => ScreenCatalogue.ScreensFor(entry.Id).Contains(screen));
    }

    [Fact]
    [Trait("req", "REQ-SET-04")]
    public void EveryCatalogueFeatureMaskHoldsExactlyTheBitsOfItsScreens()
    {
        // The engines test the mask on their frame step and the panel lists the screens; the two
        // must name the same screens for every feature, the badge (no screens, mask 0) included.
        foreach (CatalogueEntry entry in FeatureCatalogue.Switchable)
        {
            int expected = 0;
            foreach (Screen screen in ScreenCatalogue.ScreensFor(entry.Id))
            {
                expected |= 1 << (int)screen;
            }

            Assert.Equal(expected, ScreenCatalogue.MaskFor(entry.Id));
        }
    }

    [Theory]
    [Trait("req", "REQ-SET-04")]
    [MemberData(nameof(FeatureScreens))]
    public void EachFeatureMaskMatchesItsExpectedScreens(string featureId, Screen[] screens)
    {
        int expected = 0;
        foreach (Screen screen in screens)
        {
            expected |= 1 << (int)screen;
        }

        Assert.Equal(expected, ScreenCatalogue.MaskFor(featureId));
    }

    [Fact]
    [Trait("req", "REQ-SET-04")]
    public void NoScreenGatesTwoFeatureGroups()
    {
        // Squad and Tactics gate squad-condition and jadedness together; every other screen
        // belongs to exactly one feature, so a switch never turns off a feature it does not name.
        Assert.Equal(ScreenCatalogue.MaskFor("squad-condition"), ScreenCatalogue.MaskFor("jadedness"));
        int[] masks =
        {
            ScreenCatalogue.MaskFor("staff-numbers"),
            ScreenCatalogue.MaskFor("staff-search"),
            ScreenCatalogue.MaskFor("squad-condition"),
            ScreenCatalogue.MaskFor("merged-technicals"),
            ScreenCatalogue.MaskFor("match-tiles"),
        };

        int all = 0;
        foreach (int mask in masks)
        {
            Assert.Equal(0, all & mask);
            all |= mask;
        }

        Assert.Equal((1 << ScreenCatalogue.All.Count) - 1, all);
    }

    [Theory]
    [Trait("req", "REQ-SET-04")]
    [InlineData("badge")]
    [InlineData("colours")]
    [InlineData("")]
    public void TheBadgeAndUnknownIdsHaveNoScreens(string featureId)
    {
        Assert.Empty(ScreenCatalogue.ScreensFor(featureId));
        Assert.Equal(0, ScreenCatalogue.MaskFor(featureId));
    }

    [Fact]
    [Trait("req", "REQ-SET-04")]
    public void AnUndefinedScreenThrowsForItsKeyAndHasNoBit()
    {
        _ = Assert.Throws<ArgumentOutOfRangeException>(() => ScreenCatalogue.Key((Screen)10));
        _ = Assert.Throws<ArgumentOutOfRangeException>(() => ScreenCatalogue.Description((Screen)(-1)));
        Assert.Equal(0, ScreenCatalogue.Bit((Screen)10));
        Assert.Equal(0, ScreenCatalogue.Bit((Screen)(-1)));
    }

    [Fact]
    [Trait("req", "REQ-SET-04")]
    public void TheListsCannotBeChangedThroughACast()
    {
        Assert.False(ScreenCatalogue.All is Screen[]);
        Assert.False(ScreenCatalogue.ScreensFor("staff-numbers") is Screen[]);
        Assert.False(ScreenCatalogue.ScreensFor("match-tiles") is Screen[]);
    }

    [Fact]
    [Trait("req", "REQ-PERF-01")]
    public void TheListsAreMadeOnce()
    {
        Assert.Same(ScreenCatalogue.ScreensFor("jadedness"), ScreenCatalogue.ScreensFor("squad-condition"));
        Assert.Same(ScreenCatalogue.ScreensFor("staff-numbers"), ScreenCatalogue.ScreensFor("staff-numbers"));
        Assert.Same(ScreenCatalogue.ScreensFor("badge"), ScreenCatalogue.ScreensFor("no-such-feature"));
    }
}
