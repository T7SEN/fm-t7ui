// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core.StaffSearch;

using Xunit;

namespace T7UI.Core.Tests.StaffSearch;

public sealed class StaffLevelWordsTests
{
    // Test words only. In the game both sides come from the game's own translation table.
    private static readonly string[] Words =
    {
        "w0", "w1", "w2", "w3", "w4", "w5", "w6", "w7", "w8",
    };

    // The band of each staff value 1 to 20 as the 27.1.1 collection gives it (Quantise).
    private static readonly int[] Build2711 =
    {
        1, 1, 1, 2, 2, 2, 3, 3, 3, 4, 4, 5, 5, 5, 6, 6, 6, 7, 7, 8,
    };

    // A patch that moves Good to 11-14 and gives Elite 19-20.
    private static readonly int[] Moved =
    {
        1, 1, 1, 2, 2, 2, 3, 3, 3, 4, 5, 5, 5, 5, 6, 6, 6, 7, 8, 8,
    };

    [Fact]
    [Trait("req", "REQ-STAFF-05")]
    public void EachBandWordShowsItsRange()
    {
        StaffLevelWords words = Filled();
        Assert.Equal("1-3", words.RangeFor("w1"));
        Assert.Equal("15-17", words.RangeFor("w6"));
        Assert.Equal("20", words.RangeFor("w8"));
    }

    [Fact]
    [Trait("req", "REQ-STAFF-05")]
    public void TheNoneBandsWordKeepsTheGamesWord()
    {
        StaffLevelWords words = Filled();
        Assert.True(words.TryBand("w0", out int band));
        Assert.Equal(0, band);
        Assert.Null(words.RangeFor("w0"));
    }

    [Theory]
    [Trait("req", "REQ-STAFF-05")]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("w9")]
    [InlineData("W1")]
    [InlineData(" w1")]
    [InlineData("w1 ")]
    [InlineData("w")]
    public void AnyOtherTextKeepsTheGamesWord(string? shown)
    {
        StaffLevelWords words = Filled();
        Assert.Null(words.RangeFor(shown));
        Assert.False(words.TryBand(shown, out int band));
        Assert.Equal(-1, band);
    }

    [Fact]
    [Trait("req", "REQ-STAFF-05")]
    public void AWordOfTwoBandsKeepsTheGamesWord()
    {
        StaffLevelWords words = Filled();
        words.Add(5, "w6");
        Assert.Null(words.RangeFor("w6"));
        Assert.False(words.TryBand("w6", out _));
        Assert.Equal("1-3", words.RangeFor("w1"));
    }

    [Fact]
    [Trait("req", "REQ-STAFF-05")]
    public void TheSameWordInBothColumnsOfOneBandStaysClear()
    {
        StaffLevelWords words = Filled();
        words.Add(6, "w6");
        Assert.Equal("15-17", words.RangeFor("w6"));
    }

    [Fact]
    [Trait("req", "REQ-STAFF-05")]
    public void AGenderedWordMapsToItsBandToo()
    {
        StaffLevelWords words = Filled();
        words.Add(6, "w6-g");
        Assert.Equal("15-17", words.RangeFor("w6-g"));
    }

    [Theory]
    [Trait("req", "REQ-STAFF-05")]
    [InlineData(-1)]
    [InlineData(StaffLevelRanges.MaxBand + 1)]
    public void BandsOutsideTheTableAreIgnored(int band)
    {
        StaffLevelWords words = new();
        words.Add(band, "x");
        Assert.Equal(0, words.Count);
        Assert.Null(words.RangeFor("x"));
    }

    [Fact]
    [Trait("req", "REQ-STAFF-05")]
    public void EmptyWordsAreIgnoredAndClearEmptiesTheTable()
    {
        StaffLevelWords words = Filled();
        words.Add(3, null);
        words.Add(3, string.Empty);
        Assert.Equal(9, words.Count);
        words.Clear();
        Assert.Equal(0, words.Count);
        Assert.Null(words.RangeFor("w1"));
    }

    [Fact]
    [Trait("req", "REQ-STAFF-05")]
    public void AnEmptyTableKeepsEveryWord()
    {
        Assert.Null(new StaffLevelWords().RangeFor("w1"));
    }

    [Fact]
    [Trait("req", "REQ-STAFF-05")]
    public void WithoutTheGamesRangesEveryWordIsKept()
    {
        StaffLevelWords words = Filled();
        words.Ranges = null;
        Assert.True(words.TryBand("w6", out int band));
        Assert.Equal(6, band);
        Assert.Null(words.RangeFor("w6"));
    }

    [Fact]
    [Trait("req", "REQ-STAFF-05")]
    public void TheRangesComeFromTheGamesBandList()
    {
        StaffLevelWords words = Filled();
        words.Ranges = StaffLevelRanges.FromBands(Moved);
        Assert.Equal("11-14", words.RangeFor("w5"));
        Assert.Equal("19-20", words.RangeFor("w8"));
    }

    private static StaffLevelWords Filled()
    {
        StaffLevelWords words = new()
        {
            Ranges = StaffLevelRanges.FromBands(Build2711),
        };
        for (int band = 0; band < Words.Length; band++)
        {
            words.Add(band, Words[band]);
        }

        return words;
    }
}
