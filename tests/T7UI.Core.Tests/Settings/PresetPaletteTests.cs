// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core.Settings;

using Xunit;

namespace T7UI.Core.Tests.Settings;

public sealed class PresetPaletteTests
{
    public static TheoryData<string, string> Colours { get; } = new()
    {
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
    public void TheKRoll93StyleColoursAreAllDifferent()
    {
        RgbaColour[] steps = { PresetPalette.KRollGrey, PresetPalette.KRollWhite, PresetPalette.KRollGreen, PresetPalette.KRollOrange };

        Assert.Equal(steps.Length, steps.Distinct().Count());
    }

    private static RgbaColour ColourNamed(string name)
    {
        return name switch
        {
            "KRollGrey" => PresetPalette.KRollGrey,
            "KRollWhite" => PresetPalette.KRollWhite,
            "KRollGreen" => PresetPalette.KRollGreen,
            _ => PresetPalette.KRollOrange,
        };
    }
}
