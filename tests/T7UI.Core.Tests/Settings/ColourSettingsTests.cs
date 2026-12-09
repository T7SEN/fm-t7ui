// SPDX-License-Identifier: GPL-3.0-only
using System.Globalization;

using T7UI.Core.Settings;

using Xunit;

namespace T7UI.Core.Tests.Settings;

public sealed class ColourSettingsTests
{
    private const string FourColours = "#9E9E9EFF, #FFFFFFFF, #4CAF50FF, #FF9800FF";
    private const string BothOrNeither = "set both the thresholds and the colours, or leave both empty";
    private const string NotWholeNumbers = "thresholds must be whole numbers, comma separated";
    private const string BadColour = "colours must be #RRGGBBAA";

    private static readonly int[] SixElevenSixteen = { 6, 11, 16 };

    [Theory]
    [Trait("req", "REQ-SET-01")]
    [InlineData(null, null)]
    [InlineData("", "")]
    [InlineData("  ", " \t")]
    [InlineData(null, "")]
    public void BothBlankMeansNoOverride(string? thresholds, string? colours)
    {
        ColourParse parse = ColourSettings.Parse(ValueScale.Condition, thresholds, colours);

        Assert.True(parse.IsValid);
        Assert.Null(parse.Bands);
        Assert.Null(parse.BadKey);
        Assert.Null(parse.Problem);
    }

    [Fact]
    [Trait("req", "REQ-COL-03")]
    public void ValidPairGivesTheBands()
    {
        ColourParse parse = ColourSettings.Parse(ValueScale.Condition, "6, 11, 16", FourColours);

        Assert.True(parse.IsValid);
        Assert.Null(parse.BadKey);
        Assert.NotNull(parse.Bands);
        Assert.Equal(SixElevenSixteen, parse.Bands.Thresholds);
        Assert.Equal(
            new[] { new RgbaColour(158, 158, 158, 255), new RgbaColour(255, 255, 255, 255), new RgbaColour(76, 175, 80, 255), new RgbaColour(255, 152, 0, 255) },
            parse.Bands.Colours);
        Assert.Equal(new RgbaColour(76, 175, 80, 255), parse.Bands.For(12));
    }

    [Fact]
    [Trait("req", "REQ-SET-01")]
    public void SpacesAroundCommasAreAllowed()
    {
        ColourParse parse = ColourSettings.Parse(ValueScale.Condition, " 6 ,11,   16 ", "#9E9E9EFF,#FFFFFFFF ,  #4CAF50FF,#FF9800FF");

        Assert.True(parse.IsValid);
        Assert.Equal(SixElevenSixteen, parse.Bands!.Thresholds);
    }

    [Fact]
    [Trait("req", "REQ-SET-01")]
    public void ThresholdsWithoutColoursBlameTheColours()
    {
        ColourParse parse = ColourSettings.Parse(ValueScale.Condition, "6, 11, 16", " ");

        Assert.False(parse.IsValid);
        Assert.Null(parse.Bands);
        Assert.Equal("ConditionColours", parse.BadKey);
        Assert.Equal(BothOrNeither, parse.Problem);
    }

    [Fact]
    [Trait("req", "REQ-SET-01")]
    public void ColoursWithoutThresholdsBlameTheThresholds()
    {
        ColourParse parse = ColourSettings.Parse(ValueScale.Condition, null, FourColours);

        Assert.False(parse.IsValid);
        Assert.Equal("ConditionThresholds", parse.BadKey);
        Assert.Equal(BothOrNeither, parse.Problem);
    }

    [Theory]
    [Trait("req", "REQ-SET-01")]
    [InlineData("6, x, 16")]
    [InlineData("6,,16")]
    [InlineData("6, 11,")]
    [InlineData(",6")]
    [InlineData("6.5")]
    [InlineData("6;11;16")]
    [InlineData("1 000")]
    [InlineData("+")]
    [InlineData("99999999999")]
    public void ThresholdsMustBeWholeNumbers(string thresholds)
    {
        ColourParse parse = ColourSettings.Parse(ValueScale.Condition, thresholds, FourColours);

        Assert.False(parse.IsValid);
        Assert.Null(parse.Bands);
        Assert.Equal("ConditionThresholds", parse.BadKey);
        Assert.Equal(NotWholeNumbers, parse.Problem);
    }

    [Fact]
    [Trait("req", "REQ-SET-01")]
    public void ElevenThresholdsAreTooMany()
    {
        ColourParse parse = ColourSettings.Parse(ValueScale.Condition, "5, 10, 15, 20, 25, 30, 35, 40, 45, 50, 55", FourColours);

        Assert.Equal("ConditionThresholds", parse.BadKey);
        Assert.Equal("between 1 and 10 thresholds", parse.Problem);
    }

    [Fact]
    [Trait("req", "REQ-COL-03")]
    public void TenThresholdsAreAllowed()
    {
        const string colours = "#000000FF, #111111FF, #222222FF, #333333FF, #444444FF, #555555FF, #666666FF, #777777FF, #888888FF, #999999FF, #AAAAAAFF";

        ColourParse parse = ColourSettings.Parse(ValueScale.Condition, "10, 20, 30, 40, 50, 60, 70, 80, 90, 100", colours);

        Assert.True(parse.IsValid);
        Assert.Equal(10, parse.Bands!.Thresholds.Count);
        Assert.Equal(11, parse.Bands.Colours.Count);
    }

    [Theory]
    [Trait("req", "REQ-SET-01")]
    [InlineData("0, 11")]
    [InlineData("6, 101")]
    [InlineData("0")]
    [InlineData("-3")]
    public void ConditionThresholdsMustBeAboveZeroAndAtMostAHundred(string thresholds)
    {
        ColourParse parse = ColourSettings.Parse(ValueScale.Condition, thresholds, "#9E9E9EFF, #FFFFFFFF, #4CAF50FF");

        Assert.Equal("ConditionThresholds", parse.BadKey);
        Assert.Equal("each threshold must be above 0 and at most 100", parse.Problem);
    }

    [Fact]
    [Trait("req", "REQ-SET-01")]
    public void JadednessRangeAllowsNegativeThresholds()
    {
        ColourParse below = ColourSettings.Parse(ValueScale.Jadedness, "-500, 0", "#9E9E9EFF, #FFFFFFFF, #4CAF50FF");
        ColourParse inside = ColourSettings.Parse(ValueScale.Jadedness, "-499, 0, 1000", FourColours);

        Assert.Equal("JadednessThresholds", below.BadKey);
        Assert.Equal("each threshold must be above -500 and at most 1000", below.Problem);
        Assert.True(inside.IsValid);
        Assert.Equal(new[] { -499, 0, 1000 }, inside.Bands!.Thresholds);
    }

    [Theory]
    [Trait("req", "REQ-SET-01")]
    [InlineData("11, 6, 16")]
    [InlineData("6, 6, 16")]
    public void ThresholdsMustGoUp(string thresholds)
    {
        ColourParse parse = ColourSettings.Parse(ValueScale.Condition, thresholds, FourColours);

        Assert.Equal("ConditionThresholds", parse.BadKey);
        Assert.Equal("thresholds must go up", parse.Problem);
    }

    [Theory]
    [Trait("req", "REQ-SET-01")]
    [InlineData("#9E9E9EFF, #FFFFFF, #4CAF50FF, #FF9800FF")]
    [InlineData("#9E9E9EFF, , #4CAF50FF, #FF9800FF")]
    [InlineData("#9E9E9EFF, #FFFFFFFF, #4CAF50FF, #FF9800FF,")]
    [InlineData("grey, white, green, orange")]
    public void ColoursMustBeRgbaHex(string colours)
    {
        ColourParse parse = ColourSettings.Parse(ValueScale.Condition, "6, 11, 16", colours);

        Assert.False(parse.IsValid);
        Assert.Null(parse.Bands);
        Assert.Equal("ConditionColours", parse.BadKey);
        Assert.Equal(BadColour, parse.Problem);
    }

    [Fact]
    [Trait("req", "REQ-SET-01")]
    public void ColoursMustBeOneMoreThanThresholds()
    {
        ColourParse parse = ColourSettings.Parse(ValueScale.Condition, "6, 11, 16", "#9E9E9EFF, #FFFFFFFF, #4CAF50FF");

        Assert.Equal("ConditionColours", parse.BadKey);
        Assert.Equal("needs 4 colours for 3 thresholds", parse.Problem);
    }

    [Fact]
    [Trait("req", "REQ-SET-01")]
    public void OneThresholdNeedsTwoColours()
    {
        ColourParse parse = ColourSettings.Parse(ValueScale.Sharpness, "50", FourColours);

        Assert.Equal("SharpnessColours", parse.BadKey);
        Assert.Equal("needs 2 colours for 1 threshold", parse.Problem);
    }

    [Fact]
    [Trait("req", "REQ-SET-01")]
    public void ThresholdProblemsComeBeforeColourProblems()
    {
        ColourParse parse = ColourSettings.Parse(ValueScale.Condition, "6, x", "red");

        Assert.Equal("ConditionThresholds", parse.BadKey);
        Assert.Equal(NotWholeNumbers, parse.Problem);
    }

    [Fact]
    [Trait("req", "REQ-SET-01")]
    public void NumbersAreReadTheSameInEveryCulture()
    {
        CultureInfo before = CultureInfo.CurrentCulture;
        CultureInfo odd = (CultureInfo)CultureInfo.InvariantCulture.Clone();
        odd.NumberFormat.NegativeSign = "~";
        try
        {
            CultureInfo.CurrentCulture = odd;

            ColourParse parse = ColourSettings.Parse(ValueScale.Jadedness, "-100, 500", "#9E9E9EFF, #FFFFFFFF, #4CAF50FF");

            Assert.True(parse.IsValid);
            Assert.Equal(new[] { -100, 500 }, parse.Bands!.Thresholds);
        }
        finally
        {
            CultureInfo.CurrentCulture = before;
        }
    }

    [Theory]
    [Trait("req", "REQ-SET-01")]
    [InlineData("6", "")]
    [InlineData("x", FourColours)]
    [InlineData("1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11", FourColours)]
    [InlineData("0", "#9E9E9EFF, #FFFFFFFF")]
    [InlineData("11, 6", FourColours)]
    [InlineData("6, 11, 16", "red")]
    [InlineData("6, 11, 16", "#9E9E9EFF")]
    public void ProblemsAreShortAndUseNoDashes(string thresholds, string colours)
    {
        ColourParse parse = ColourSettings.Parse(ValueScale.Condition, thresholds, colours);

        Assert.NotNull(parse.Problem);
        Assert.DoesNotContain('\u2013', parse.Problem);
        Assert.DoesNotContain('\u2014', parse.Problem);
        Assert.InRange(parse.Problem.Length, 1, 80);
    }
}
