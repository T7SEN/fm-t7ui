// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core.StaffNumbers;
using T7UI.Core.StaffSearch;

using Xunit;

namespace T7UI.Core.Tests.StaffSearch;

public sealed class StaffLevelRangesTests
{
    // The band of each staff value 1 to 20 as the 27.1.1 collection gives it (Quantise).
    private static readonly int[] Build2711 =
    {
        1, 1, 1, 2, 2, 2, 3, 3, 3, 4, 4, 5, 5, 5, 6, 6, 6, 7, 7, 8,
    };

    private static readonly int[] LevelBands = { 1, 2, 3, 4, 5, 6, 7, 8 };
    private static readonly int[] LevelSamples = { 3, 6, 9, 11, 14, 17, 19, 20 };
    private static readonly int[] LevelBandsAndZero = { 1, 2, 3, 4, 5, 6, 7, 8, 0 };
    private static readonly int[] LevelSamplesAndZero = { 3, 6, 9, 11, 14, 17, 19, 20, 0 };
    private static readonly int[] OnlyBandZero = { 0 };

    [Theory]
    [Trait("req", "REQ-STAFF-05")]
    [InlineData(1, "1-3")]
    [InlineData(2, "4-6")]
    [InlineData(3, "7-9")]
    [InlineData(4, "10-11")]
    [InlineData(5, "12-14")]
    [InlineData(6, "15-17")]
    [InlineData(7, "18-19")]
    [InlineData(8, "20")]
    public void EveryBandShowsTheStaffValuesTheGameGivesIt(int band, string expected)
    {
        Assert.Equal(expected, Ranges(Build2711).RangeText(band));
    }

    [Fact]
    [Trait("req", "REQ-STAFF-05")]
    [Trait("req", "REQ-CORE-06")]
    public void TheRangesFollowTheGamesBandsNotAFixedTable()
    {
        // A patch that moves Good to 11-14 and gives Elite 19-20.
        int[] moved = { 1, 1, 1, 2, 2, 2, 3, 3, 3, 4, 5, 5, 5, 5, 6, 6, 6, 7, 8, 8 };
        StaffLevelRanges ranges = Ranges(moved);
        Assert.Equal("10", ranges.RangeText(4));
        Assert.Equal("11-14", ranges.RangeText(5));
        Assert.Equal("18", ranges.RangeText(7));
        Assert.Equal("19-20", ranges.RangeText(8));
        Assert.False(StaffLevelRanges.MatchesFixedTable(moved));
        Assert.True(StaffLevelRanges.MatchesFixedTable(Build2711));
    }

    [Fact]
    [Trait("req", "REQ-STAFF-05")]
    public void ASingleValueBandShowsOneNumber()
    {
        StaffLevelRanges ranges = Ranges(Build2711);
        Assert.True(ranges.TryRange(8, out int low, out int high));
        Assert.Equal(20, low);
        Assert.Equal(20, high);
        Assert.Equal("20", ranges.RangeText(8));
    }

    [Fact]
    [Trait("req", "REQ-STAFF-05")]
    public void ContiguousBandsCoverOneToTwentyWithoutGaps()
    {
        StaffLevelRanges ranges = Ranges(Build2711);
        int next = StaffLevelRanges.StaffMin;
        foreach (int band in ranges.Bands)
        {
            Assert.True(ranges.TryRange(band, out int low, out int high));
            Assert.Equal(next, low);
            Assert.True(high >= low);
            next = high + 1;
        }

        Assert.Equal(StaffLevelRanges.StaffMax + 1, next);
        Assert.Equal(LevelBands, ranges.Bands);
    }

    [Theory]
    [Trait("req", "REQ-STAFF-05")]
    [InlineData(0)]
    [InlineData(9)]
    [InlineData(-1)]
    [InlineData(int.MinValue)]
    [InlineData(int.MaxValue)]
    public void ABandWithNoValueFromOneToTwentyHasNoRange(int band)
    {
        StaffLevelRanges ranges = Ranges(Build2711);
        Assert.Null(ranges.RangeText(band));
        Assert.False(ranges.TryRange(band, out _, out _));
        Assert.Equal(-1, ranges.SampleValue(band));
    }

    [Fact]
    [Trait("req", "REQ-STAFF-05")]
    public void ABandWhoseValuesAreSplitGivesNoRanges()
    {
        int[] split = { 1, 1, 1, 2, 2, 2, 1, 3, 3, 4, 4, 5, 5, 5, 6, 6, 6, 7, 7, 8 };
        Assert.Null(StaffLevelRanges.FromBands(split));
    }

    [Theory]
    [Trait("req", "REQ-STAFF-05")]
    [InlineData(19)]
    [InlineData(21)]
    [InlineData(0)]
    public void AListOfTheWrongLengthGivesNoRanges(int length)
    {
        Assert.Null(StaffLevelRanges.FromBands(new int[length]));
        Assert.Null(StaffLevelRanges.FromBands(null));
    }

    [Theory]
    [Trait("req", "REQ-STAFF-05")]
    [InlineData(-1)]
    [InlineData(StaffLevelRanges.MaxBand + 1)]
    public void ABandOutsideTheTableGivesNoRanges(int band)
    {
        int[] bands = (int[])Build2711.Clone();
        bands[19] = band;
        Assert.Null(StaffLevelRanges.FromBands(bands));
    }

    [Fact]
    [Trait("req", "REQ-STAFF-05")]
    public void OneBandForEveryValueShowsOneToTwenty()
    {
        StaffLevelRanges ranges = Ranges(new int[20]);
        Assert.Equal("1-20", ranges.RangeText(0));
        Assert.Equal(OnlyBandZero, ranges.Bands);
    }

    [Fact]
    [Trait("req", "REQ-STAFF-05")]
    public void RangesUseTheAsciiHyphenMinus()
    {
        string? text = Ranges(Build2711).RangeText(6);
        Assert.NotNull(text);
        foreach (char c in text)
        {
            Assert.True(c == '-' || char.IsAsciiDigit(c));
        }

        Assert.Contains('-', text);
    }

    [Fact]
    [Trait("req", "REQ-STAFF-05")]
    public void RangeTextIsTheSameObjectEveryTime()
    {
        StaffLevelRanges ranges = Ranges(Build2711);
        Assert.Same(ranges.RangeText(5), ranges.RangeText(5));
    }

    [Fact]
    [Trait("req", "REQ-STAFF-05")]
    public void EachBandsSampleIsItsHighestValueFromTheSameList()
    {
        StaffLevelRanges ranges = Ranges(Build2711);
        foreach (int band in ranges.Bands)
        {
            int value = ranges.SampleValue(band);
            Assert.Equal(band, Build2711[value - 1]);
        }

        Assert.Equal(17, ranges.SampleValue(6));
        Assert.Equal(20, ranges.SampleValue(8));
    }

    [Fact]
    [Trait("req", "REQ-STAFF-05")]
    public void TheBandOfZeroIsLookedUpTooWhenItHoldsNoStaffValue()
    {
        StaffLevelRanges ranges = Ranges(Build2711);
        int[] values = ranges.LookupValues(0, out int[] bands);
        Assert.Equal(LevelBandsAndZero, bands);
        Assert.Equal(LevelSamplesAndZero, values);
    }

    [Fact]
    [Trait("req", "REQ-STAFF-05")]
    public void TheBandOfZeroIsNotLookedUpTwice()
    {
        StaffLevelRanges ranges = Ranges(Build2711);
        int[] values = ranges.LookupValues(1, out int[] bands);
        Assert.Equal(LevelBands, bands);
        Assert.Equal(LevelSamples, values);
    }

    [Fact]
    [Trait("req", "REQ-STAFF-05")]
    public void TheDescriptionNamesEveryBandAndRange()
    {
        Assert.Equal("1:1-3 2:4-6 3:7-9 4:10-11 5:12-14 6:15-17 7:18-19 8:20", Ranges(Build2711).Describe());
    }

    [Fact]
    [Trait("req", "REQ-STAFF-05")]
    public void TheFixedTableCheckNeedsTwentyValues()
    {
        Assert.False(StaffLevelRanges.MatchesFixedTable(null));
        Assert.False(StaffLevelRanges.MatchesFixedTable(new int[19]));
    }

    [Fact]
    [Trait("req", "REQ-STAFF-05")]
    public void TheFixedTableAgreesWithTheBandList()
    {
        for (int value = StaffLevelRanges.StaffMin; value <= StaffLevelRanges.StaffMax; value++)
        {
            Assert.Equal(CoachingRatingBands.BandOf(value), Build2711[value - 1]);
        }
    }

    private static StaffLevelRanges Ranges(int[] bandOfValue)
    {
        StaffLevelRanges? ranges = StaffLevelRanges.FromBands(bandOfValue);
        Assert.NotNull(ranges);
        return ranges;
    }
}
