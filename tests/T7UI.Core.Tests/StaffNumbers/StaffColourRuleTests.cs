// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core.Settings;
using T7UI.Core.StaffNumbers;
using T7UI.Core.StaffTable;

using Xunit;

namespace T7UI.Core.Tests.StaffNumbers;

public sealed class StaffColourRuleTests
{
    [Fact]
    [Trait("req", "REQ-COL-02")]
    public void OnlyAShownNumberTakesABandColour()
    {
        Assert.True(StaffColourRule.TakesBandColour(StaffValueAction.ShowNumber));
        Assert.False(StaffColourRule.TakesBandColour(StaffValueAction.ShowBandWord));
        Assert.False(StaffColourRule.TakesBandColour(StaffValueAction.UseGameBinding));
        Assert.False(StaffColourRule.TakesBandColour(StaffValueAction.LeaveAsShown));
    }

    [Theory]
    [Trait("req", "REQ-COL-02")]
    [InlineData(StaffCellShape.Profile, true)]
    [InlineData(StaffCellShape.Table, true)]
    [InlineData(StaffCellShape.DataTable, true)]
    [InlineData(StaffCellShape.Scout, false)]
    public void ScoutCellsKeepTheGamesLook(StaffCellShape shape, bool expected)
    {
        Assert.Equal(expected, StaffColourRule.ShapeTakesColour(shape));
    }

    [Theory]
    [Trait("req", "REQ-COL-02")]
    [InlineData(StaffValueKind.SignedWhole, 1L, 0UL, 1)]
    [InlineData(StaffValueKind.SignedWhole, 20L, 0UL, 20)]
    [InlineData(StaffValueKind.UnsignedWhole, 0L, 16UL, 16)]
    [InlineData(StaffValueKind.SignedWhole, 21L, 0UL, 0)]
    [InlineData(StaffValueKind.SignedWhole, 0L, 0UL, 0)]
    [InlineData(StaffValueKind.UnsignedWhole, 0L, 21UL, 0)]
    [InlineData(StaffValueKind.UnsignedWhole, 0L, ulong.MaxValue, 0)]
    [InlineData(StaffValueKind.Fraction, 7L, 7UL, 0)]
    [InlineData(StaffValueKind.Missing, 7L, 7UL, 0)]
    public void TheShownValueIsTheNumberTheCellShows(StaffValueKind kind, long signedWhole, ulong unsignedWhole, int expected)
    {
        Assert.Equal(expected, StaffColourRule.ShownValue(kind, signedWhole, unsignedWhole));
    }

    [Fact]
    [Trait("req", "REQ-COL-02")]
    public void EveryShownNumberFindsAKRollBand()
    {
        ColourBands bands = PresetBands.AttributeDefault(Preset.KRoll93Style)!;
        for (long value = StaffValueRule.Lowest; value <= StaffValueRule.Highest; value++)
        {
            StaffValueAction action = StaffValueRule.Decide(StaffValueKind.SignedWhole, value, 0, out _);
            Assert.True(StaffColourRule.TakesBandColour(action));
            int band = bands.IndexOf(StaffColourRule.ShownValue(StaffValueKind.SignedWhole, value, 0));
            Assert.InRange(band, 0, bands.Colours.Count - 1);
        }

        Assert.Equal(PresetPalette.KRollGrey, bands.For(StaffColourRule.ShownValue(StaffValueKind.SignedWhole, 5, 0)));
        Assert.Equal(PresetPalette.KRollOrange, bands.For(StaffColourRule.ShownValue(StaffValueKind.SignedWhole, 16, 0)));
    }

    [Fact]
    [Trait("req", "REQ-COL-03")]
    public void BandsCompareByContent()
    {
        ColourBands a = new(new List<int> { 6, 11, 16 }, new List<RgbaColour> { PresetPalette.KRollGrey, PresetPalette.KRollWhite, PresetPalette.KRollGreen, PresetPalette.KRollOrange });
        ColourBands same = new(new List<int> { 6, 11, 16 }, new List<RgbaColour> { PresetPalette.KRollGrey, PresetPalette.KRollWhite, PresetPalette.KRollGreen, PresetPalette.KRollOrange });
        ColourBands otherThreshold = new(new List<int> { 6, 12, 16 }, a.Colours);
        ColourBands otherColour = new(a.Thresholds, new List<RgbaColour> { PresetPalette.KRollGrey, PresetPalette.KRollWhite, PresetPalette.KRollGreen, PresetPalette.KRollWhite });
        ColourBands shorter = new(new List<int> { 6, 11 }, new List<RgbaColour> { PresetPalette.KRollGrey, PresetPalette.KRollWhite, PresetPalette.KRollGreen });

        Assert.True(StaffColourRule.SameBands(a, same));
        Assert.True(StaffColourRule.SameBands(null, null));
        Assert.False(StaffColourRule.SameBands(a, null));
        Assert.False(StaffColourRule.SameBands(null, a));
        Assert.False(StaffColourRule.SameBands(a, otherThreshold));
        Assert.False(StaffColourRule.SameBands(a, otherColour));
        Assert.False(StaffColourRule.SameBands(a, shorter));
    }

    [Fact]
    [Trait("req", "REQ-COL-01")]
    public void TheGamePresetWithNoOverrideColoursNothing()
    {
        Assert.Null(PresetBands.Effective(ValueScale.Attribute, Preset.Game, null));
        Assert.True(StaffColourRule.SameBands(PresetBands.Effective(ValueScale.Attribute, Preset.Game, null), null));
    }
}
