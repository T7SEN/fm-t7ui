// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core.Settings;
using T7UI.Core.Squad;

using Xunit;

namespace T7UI.Core.Tests.Squad;

public sealed class SquadBandsTests
{
    // The game's --colours-linear-scale-strong steps.
    private static readonly RgbaColour Strong1 = new(0xFD, 0x53, 0x53, 0xFF);
    private static readonly RgbaColour Strong2 = new(0xF9, 0x6A, 0x2F, 0xFF);
    private static readonly RgbaColour Strong3 = new(0xF5, 0x82, 0x07, 0xFF);
    private static readonly RgbaColour Strong5 = new(0xFC, 0xD1, 0x10, 0xFF);
    private static readonly RgbaColour Strong7 = new(0xD4, 0xF0, 0x21, 0xFF);
    private static readonly RgbaColour Strong8 = new(0xB5, 0xED, 0x28, 0xFF);
    private static readonly RgbaColour Strong10 = new(0x4E, 0xEB, 0x3D, 0xFF);

    private static readonly int[] ConditionThresholds = { 51, 66, 76, 86 };
    private static readonly int[] SharpnessThresholds = { 15, 30, 45, 61, 73, 85 };
    private static readonly int[] JadednessThresholds = { 1, 400, 600, 800 };
    private static readonly int[] OneThreshold = { 50 };

    public static TheoryData<string> SquadScaleNames { get; } = new() { "Condition", "Sharpness", "Jadedness" };

    [Fact]
    [Trait("req", "REQ-SQUAD-01")]
    public void ConditionHasTheGamesBands()
    {
        ColourBands bands = SquadBands.Condition;

        Assert.Equal(ConditionThresholds, bands.Thresholds);
        Assert.Equal(new[] { Strong1, Strong3, Strong5, Strong8, Strong10 }, bands.Colours);
    }

    [Fact]
    [Trait("req", "REQ-SQUAD-02")]
    public void SharpnessHasTheGamesBands()
    {
        ColourBands bands = SquadBands.Sharpness;

        Assert.Equal(SharpnessThresholds, bands.Thresholds);
        Assert.Equal(new[] { Strong1, Strong2, Strong3, Strong5, Strong7, Strong8, Strong10 }, bands.Colours);
    }

    [Fact]
    [Trait("req", "REQ-SQUAD-06")]
    public void JadednessHasTheGamesBandsWithHigherMoreJaded()
    {
        ColourBands bands = SquadBands.Jadedness;

        Assert.Equal(JadednessThresholds, bands.Thresholds);
        Assert.Equal(new[] { Strong10, Strong8, Strong5, Strong3, Strong1 }, bands.Colours);
    }

    [Theory]
    [Trait("req", "REQ-SQUAD-01")]
    [InlineData(0, 0xFD)]
    [InlineData(50, 0xFD)]
    [InlineData(51, 0xF5)]
    [InlineData(65, 0xF5)]
    [InlineData(66, 0xFC)]
    [InlineData(75, 0xFC)]
    [InlineData(76, 0xB5)]
    [InlineData(85, 0xB5)]
    [InlineData(86, 0x4E)]
    [InlineData(100, 0x4E)]
    public void ConditionBoundariesStartTheirBand(int value, int red)
    {
        Assert.Equal(red, SquadBands.Condition.For(value).R);
    }

    [Theory]
    [Trait("req", "REQ-SQUAD-02")]
    [InlineData(0, 0xFD)]
    [InlineData(14, 0xFD)]
    [InlineData(15, 0xF9)]
    [InlineData(29, 0xF9)]
    [InlineData(30, 0xF5)]
    [InlineData(44, 0xF5)]
    [InlineData(45, 0xFC)]
    [InlineData(60, 0xFC)]
    [InlineData(61, 0xD4)]
    [InlineData(72, 0xD4)]
    [InlineData(73, 0xB5)]
    [InlineData(84, 0xB5)]
    [InlineData(85, 0x4E)]
    [InlineData(100, 0x4E)]
    public void SharpnessBoundariesStartTheirBand(int value, int red)
    {
        Assert.Equal(red, SquadBands.Sharpness.For(value).R);
    }

    [Theory]
    [Trait("req", "REQ-SQUAD-06")]
    [InlineData(-500, 0x4E)]
    [InlineData(0, 0x4E)]
    [InlineData(1, 0xB5)]
    [InlineData(399, 0xB5)]
    [InlineData(400, 0xFC)]
    [InlineData(599, 0xFC)]
    [InlineData(600, 0xF5)]
    [InlineData(799, 0xF5)]
    [InlineData(800, 0xFD)]
    [InlineData(1000, 0xFD)]
    public void JadednessBoundariesStartTheirBand(int value, int red)
    {
        Assert.Equal(red, SquadBands.Jadedness.For(value).R);
    }

    [Theory]
    [Trait("req", "REQ-COL-03")]
    [MemberData(nameof(SquadScaleNames))]
    public void EachDefaultHasOneMoreColourThanThresholds(string name)
    {
        ColourBands bands = BandsNamed(name);

        Assert.Equal(bands.Thresholds.Count + 1, bands.Colours.Count);
    }

    [Theory]
    [Trait("req", "REQ-COL-03")]
    [MemberData(nameof(SquadScaleNames))]
    public void EachDefaultFitsItsScale(string name)
    {
        ColourBands bands = BandsNamed(name);
        ValueScale scale = ScaleNamed(name);

        for (int i = 0; i < bands.Thresholds.Count; i++)
        {
            Assert.InRange(bands.Thresholds[i], scale.Min + 1, scale.Max);
            if (i > 0)
            {
                Assert.True(bands.Thresholds[i] > bands.Thresholds[i - 1]);
            }
        }

        foreach (RgbaColour colour in bands.Colours)
        {
            Assert.Equal(255, colour.A);
        }
    }

    [Fact]
    [Trait("req", "REQ-PERF-01")]
    public void TheDefaultsAreMadeOnce()
    {
        Assert.Same(SquadBands.Condition, SquadBands.Condition);
        Assert.Same(SquadBands.Sharpness, SquadBands.Sharpness);
        Assert.Same(SquadBands.Jadedness, SquadBands.Jadedness);
    }

    [Theory]
    [Trait("req", "REQ-COL-03")]
    [MemberData(nameof(SquadScaleNames))]
    public void TheDefaultsCannotBeChangedThroughACast(string name)
    {
        ColourBands bands = BandsNamed(name);

        Assert.False(bands.Thresholds is int[]);
        Assert.False(bands.Colours is RgbaColour[]);
    }

    [Theory]
    [Trait("req", "REQ-COL-02")]
    [InlineData(Preset.Game)]
    [InlineData(Preset.KRoll93Style)]
    public void GameAndKRoll93StyleGiveTheGamesSquadBands(Preset preset)
    {
        Assert.Same(SquadBands.Condition, SquadBands.Default(ValueScale.Condition, preset));
        Assert.Same(SquadBands.Sharpness, SquadBands.Default(ValueScale.Sharpness, preset));
        Assert.Same(SquadBands.Jadedness, SquadBands.Default(ValueScale.Jadedness, preset));
    }

    [Fact]
    [Trait("req", "REQ-COL-02")]
    public void ColourBlindSafeGivesItsOwnSquadBands()
    {
        foreach (ValueScale scale in new[] { ValueScale.Condition, ValueScale.Sharpness, ValueScale.Jadedness })
        {
            ColourBands bands = SquadBands.Default(scale, Preset.ColourBlindSafe)!;

            Assert.Same(PresetBands.SquadDefault(scale, Preset.ColourBlindSafe), bands);
            Assert.Same(bands, SquadBands.Effective(scale, Preset.ColourBlindSafe, null));
            Assert.Equal(SquadBands.Default(scale, Preset.Game)!.Thresholds, bands.Thresholds);
            Assert.NotEqual(SquadBands.Default(scale, Preset.Game)!.Colours, bands.Colours);
        }
    }

    [Fact]
    [Trait("req", "REQ-COL-01")]
    public void AttributesHaveNoSquadDefault()
    {
        foreach (Preset preset in Enum.GetValues<Preset>())
        {
            Assert.Null(SquadBands.Default(ValueScale.Attribute, preset));
            Assert.Null(SquadBands.Effective(ValueScale.Attribute, preset, null));
        }
    }

    [Fact]
    [Trait("req", "REQ-COL-03")]
    public void AnEqualScaleMadeElsewhereFindsItsDefault()
    {
        Assert.Same(SquadBands.Jadedness, SquadBands.Default(new ValueScale("Jadedness", -500, 1000), Preset.Game));
    }

    [Fact]
    [Trait("req", "REQ-COL-03")]
    public void AnUnknownScaleHasNoDefault()
    {
        Assert.Null(SquadBands.Default(new ValueScale("Morale", 0, 20), Preset.Game));
        Assert.Null(SquadBands.Default(new ValueScale("Condition", 0, 50), Preset.Game));
    }

    [Fact]
    [Trait("req", "REQ-COL-03")]
    public void ANullScaleThrows()
    {
        _ = Assert.Throws<ArgumentNullException>(() => SquadBands.Default(null!, Preset.Game));
        _ = Assert.Throws<ArgumentNullException>(() => SquadBands.Effective(null!, Preset.Game, null));
    }

    [Fact]
    [Trait("req", "REQ-COL-03")]
    public void TheUsersOverrideWins()
    {
        ColourBands mine = new(OneThreshold, new[] { Strong1, Strong10 });

        Assert.Same(mine, SquadBands.Effective(ValueScale.Condition, Preset.Game, mine));
        Assert.Same(mine, SquadBands.Effective(ValueScale.Jadedness, Preset.ColourBlindSafe, mine));
        Assert.Same(mine, SquadBands.Effective(ValueScale.Attribute, Preset.KRoll93Style, mine));
    }

    [Fact]
    [Trait("req", "REQ-COL-03")]
    public void WithoutAnOverrideTheDefaultIsUsed()
    {
        Assert.Same(SquadBands.Condition, SquadBands.Effective(ValueScale.Condition, Preset.Game, null));
        Assert.Same(SquadBands.Sharpness, SquadBands.Effective(ValueScale.Sharpness, Preset.KRoll93Style, null));
        Assert.Same(SquadBands.Default(ValueScale.Jadedness, Preset.ColourBlindSafe), SquadBands.Effective(ValueScale.Jadedness, Preset.ColourBlindSafe, null));
    }

    [Theory]
    [Trait("req", "REQ-COL-03")]
    [MemberData(nameof(SquadScaleNames))]
    public void EachDefaultWrittenAsSettingsTextReadsBackTheSame(string name)
    {
        ColourBands bands = BandsNamed(name);
        string thresholds = string.Join(", ", bands.Thresholds);
        string colours = string.Join(",", bands.Colours);

        ColourParse parse = ColourSettings.Parse(ScaleNamed(name), thresholds, colours);

        Assert.True(parse.IsValid, parse.Problem);
        Assert.NotNull(parse.Bands);

        // ColourBands compares its lists by reference, so compare the items.
        Assert.Equal(bands.Thresholds, parse.Bands!.Thresholds);
        Assert.Equal(bands.Colours, parse.Bands.Colours);
    }

    private static ColourBands BandsNamed(string name)
    {
        return name switch
        {
            "Condition" => SquadBands.Condition,
            "Sharpness" => SquadBands.Sharpness,
            _ => SquadBands.Jadedness,
        };
    }

    private static ValueScale ScaleNamed(string name)
    {
        return name switch
        {
            "Condition" => ValueScale.Condition,
            "Sharpness" => ValueScale.Sharpness,
            _ => ValueScale.Jadedness,
        };
    }
}
