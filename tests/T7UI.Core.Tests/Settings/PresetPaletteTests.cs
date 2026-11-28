// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core.Settings;

using Xunit;

namespace T7UI.Core.Tests.Settings;

public sealed class PresetPaletteTests
{
    public static TheoryData<string, string> Colours { get; } = new()
    {
        { "Cb1", "#CD6E6BFF" },
        { "Cb2", "#E8801DFF" },
        { "Cb3", "#FFDE6FFF" },
        { "Cb4", "#FAF4E6FF" },
        { "Cb5", "#89E9FEFF" },
        { "Cb6", "#53B9F7FF" },
        { "Cb7", "#4F83FFFF" },
        { "KRollGrey", "#B7B7B9FF" },
        { "KRollWhite", "#FFFFFFFF" },
        { "KRollGreen", "#4EEB3DFF" },
        { "KRollOrange", "#F58207FF" },
    };

    [Theory]
    [Trait("req", "REQ-COL-02")]
    [MemberData(nameof(Colours))]
    public void EachColourHasItsAgreedValueAndIsOpaque(string name, string expected)
    {
        RgbaColour colour = ColourNamed(name);

        Assert.Equal(expected, colour.ToString());
        Assert.Equal(255, colour.A);
    }

    [Fact]
    [Trait("req", "REQ-COL-02")]
    public void TheColourBlindSafeStepsAreAllDifferent()
    {
        RgbaColour[] steps = { PresetPalette.Cb1, PresetPalette.Cb2, PresetPalette.Cb3, PresetPalette.Cb4, PresetPalette.Cb5, PresetPalette.Cb6, PresetPalette.Cb7 };

        Assert.Equal(steps.Length, steps.Distinct().Count());
    }

    [Fact]
    [Trait("req", "REQ-COL-02")]
    public void TheColourBlindSafeEndsAreWarmForLowAndBlueForHigh()
    {
        Assert.True(PresetPalette.Cb1.R > PresetPalette.Cb1.B);
        Assert.True(PresetPalette.Cb7.B > PresetPalette.Cb7.R);
    }

    private static RgbaColour ColourNamed(string name)
    {
        return name switch
        {
            "Cb1" => PresetPalette.Cb1,
            "Cb2" => PresetPalette.Cb2,
            "Cb3" => PresetPalette.Cb3,
            "Cb4" => PresetPalette.Cb4,
            "Cb5" => PresetPalette.Cb5,
            "Cb6" => PresetPalette.Cb6,
            "Cb7" => PresetPalette.Cb7,
            "KRollGrey" => PresetPalette.KRollGrey,
            "KRollWhite" => PresetPalette.KRollWhite,
            "KRollGreen" => PresetPalette.KRollGreen,
            _ => PresetPalette.KRollOrange,
        };
    }
}
