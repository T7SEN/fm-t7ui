// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core.Settings;
using T7UI.Core.Squad;

using Xunit;

namespace T7UI.Core.Tests.Settings;

public sealed class PresetBandsTests
{
    private static readonly int[] AttributeThresholds = { 6, 11, 16 };
    private static readonly int[] OneThreshold = { 10 };

    public static TheoryData<Preset> Presets { get; } = new() { Preset.Game, Preset.KRoll93Style };

    public static TheoryData<string> ScaleNames { get; } = new() { "Attribute", "Condition", "Sharpness", "Jadedness" };

    [Fact]
    [Trait("req", "REQ-COL-01")]
    public void TheGamePresetKeepsTheGamesStaffColours()
    {
        Assert.Null(PresetBands.AttributeDefault(Preset.Game));
        Assert.Null(PresetBands.Effective(ValueScale.Attribute, Preset.Game, null));
    }

    [Fact]
    [Trait("req", "REQ-COL-02")]
    public void KRoll93StyleColoursStaffGreyWhiteGreenOrange()
    {
        ColourBands bands = PresetBands.AttributeDefault(Preset.KRoll93Style)!;

        Assert.Equal(AttributeThresholds, bands.Thresholds);
        Assert.Equal(new[] { PresetPalette.KRollGrey, PresetPalette.KRollWhite, PresetPalette.KRollGreen, PresetPalette.KRollOrange }, bands.Colours);
    }

    [Theory]
    [Trait("req", "REQ-COL-02")]
    [InlineData(1, "#B7B7B9FF")]
    [InlineData(5, "#B7B7B9FF")]
    [InlineData(6, "#FFFFFFFF")]
    [InlineData(10, "#FFFFFFFF")]
    [InlineData(11, "#4EEB3DFF")]
    [InlineData(15, "#4EEB3DFF")]
    [InlineData(16, "#F58207FF")]
    [InlineData(20, "#F58207FF")]
    public void KRoll93StyleBoundariesStartTheirBand(int value, string colour)
    {
        Assert.Equal(colour, PresetBands.AttributeDefault(Preset.KRoll93Style)!.For(value).ToString());
    }

    [Fact]
    [Trait("req", "REQ-COL-02")]
    public void AnUndefinedPresetHasNoStaffColours()
    {
        Assert.Null(PresetBands.AttributeDefault((Preset)7));
    }

    [Theory]
    [Trait("req", "REQ-COL-02")]
    [MemberData(nameof(Presets))]
    public void EveryPresetUsesTheGamesSquadBands(Preset preset)
    {
        Assert.Same(SquadBands.Condition, PresetBands.SquadDefault(ValueScale.Condition, preset));
        Assert.Same(SquadBands.Sharpness, PresetBands.SquadDefault(ValueScale.Sharpness, preset));
        Assert.Same(SquadBands.Jadedness, PresetBands.SquadDefault(ValueScale.Jadedness, preset));
    }

    [Theory]
    [Trait("req", "REQ-COL-02")]
    [MemberData(nameof(Presets))]
    public void AttributesHaveNoSquadDefault(Preset preset)
    {
        Assert.Null(PresetBands.SquadDefault(ValueScale.Attribute, preset));
    }

    [Fact]
    [Trait("req", "REQ-COL-03")]
    public void AnUnknownScaleHasNoSquadDefault()
    {
        Assert.Null(PresetBands.SquadDefault(new ValueScale("Morale", 0, 20), Preset.KRoll93Style));
        Assert.Null(PresetBands.Effective(new ValueScale("Morale", 0, 20), Preset.KRoll93Style, null));
    }

    [Fact]
    [Trait("req", "REQ-COL-03")]
    public void AnEqualScaleMadeElsewhereFindsItsBands()
    {
        Assert.Same(
            PresetBands.SquadDefault(ValueScale.Jadedness, Preset.KRoll93Style),
            PresetBands.SquadDefault(new ValueScale("Jadedness", -500, 1000), Preset.KRoll93Style));
    }

    [Fact]
    [Trait("req", "REQ-COL-02")]
    public void AnUndefinedPresetReadsAsGameForSquadValues()
    {
        Assert.Same(SquadBands.Condition, PresetBands.SquadDefault(ValueScale.Condition, (Preset)7));
    }

    [Theory]
    [Trait("req", "REQ-COL-03")]
    [MemberData(nameof(Presets))]
    public void TheUsersOverrideWinsUnderEveryPreset(Preset preset)
    {
        ColourBands mine = new(OneThreshold, new[] { PresetPalette.KRollGrey, PresetPalette.KRollOrange });

        foreach (ValueScale scale in ValueScale.All)
        {
            Assert.Same(mine, PresetBands.Effective(scale, preset, mine));
        }
    }

    [Theory]
    [Trait("req", "REQ-COL-02")]
    [MemberData(nameof(Presets))]
    public void WithoutAnOverrideEffectiveIsThePresetDefault(Preset preset)
    {
        Assert.Same(PresetBands.AttributeDefault(preset), PresetBands.Effective(ValueScale.Attribute, preset, null));
        Assert.Same(PresetBands.SquadDefault(ValueScale.Condition, preset), PresetBands.Effective(ValueScale.Condition, preset, null));
        Assert.Same(PresetBands.SquadDefault(ValueScale.Sharpness, preset), PresetBands.Effective(ValueScale.Sharpness, preset, null));
        Assert.Same(PresetBands.SquadDefault(ValueScale.Jadedness, preset), PresetBands.Effective(ValueScale.Jadedness, preset, null));
    }

    [Fact]
    [Trait("req", "REQ-COL-03")]
    public void ANullScaleThrows()
    {
        _ = Assert.Throws<ArgumentNullException>(() => PresetBands.SquadDefault(null!, Preset.Game));
        _ = Assert.Throws<ArgumentNullException>(() => PresetBands.Effective(null!, Preset.Game, null));
    }

    [Theory]
    [Trait("req", "REQ-COL-03")]
    [MemberData(nameof(ScaleNames))]
    public void EveryPresetBandSetPassesTheSettingsCheck(string name)
    {
        ValueScale scale = ScaleNamed(name);
        foreach (Preset preset in Enum.GetValues<Preset>())
        {
            ColourBands? bands = PresetBands.Effective(scale, preset, null);
            if (bands is null)
            {
                continue;
            }

            ColourParse parse = ColourSettings.Parse(scale, string.Join(", ", bands.Thresholds), string.Join(",", bands.Colours));

            Assert.True(parse.IsValid, parse.Problem);
            Assert.Equal(bands.Thresholds, parse.Bands!.Thresholds);
            Assert.Equal(bands.Colours, parse.Bands.Colours);
            Assert.All(bands.Colours, colour => Assert.Equal(255, colour.A));
        }
    }

    [Theory]
    [Trait("req", "REQ-COL-03")]
    [MemberData(nameof(ScaleNames))]
    public void ThePresetBandsCannotBeChangedThroughACast(string name)
    {
        foreach (Preset preset in Enum.GetValues<Preset>())
        {
            ColourBands? bands = PresetBands.Effective(ScaleNamed(name), preset, null);
            if (bands is null)
            {
                continue;
            }

            Assert.False(bands.Thresholds is int[]);
            Assert.False(bands.Colours is RgbaColour[]);
        }
    }

    [Fact]
    [Trait("req", "REQ-PERF-01")]
    public void ThePresetBandsAreMadeOnce()
    {
        Assert.Same(PresetBands.AttributeDefault(Preset.KRoll93Style), PresetBands.AttributeDefault(Preset.KRoll93Style));
        Assert.Same(
            PresetBands.SquadDefault(ValueScale.Sharpness, Preset.KRoll93Style),
            PresetBands.SquadDefault(ValueScale.Sharpness, Preset.KRoll93Style));
    }

    private static ValueScale ScaleNamed(string name)
    {
        return name switch
        {
            "Attribute" => ValueScale.Attribute,
            "Condition" => ValueScale.Condition,
            "Sharpness" => ValueScale.Sharpness,
            _ => ValueScale.Jadedness,
        };
    }
}
