// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core.TeamFixtures;

using Xunit;

namespace T7UI.Core.Tests.TeamFixtures;

public sealed class TileRulesTests
{
    // The proof's reads on the test save (27.2.1): the reserves slot and the top youth slot both gave
    // the U21s, the next youth slot the U18s. The dates are made up: the proof read the date only as
    // a raw game value.
    private static readonly TileRead UnderTwentyOnes = new("Under 21s", "COV U21s", "A", "In 4 days", "12/08/26");
    private static readonly TileRead UnderEighteens = new("Under 18s", "TOT U18s", "A", "In 7 days", "15/08/26");

    private static readonly bool[] NoneOfThree = { false, false, false };
    private static readonly bool[] FirstAndLast = { true, false, true };
    private static readonly bool[] FirstOnly = { true, false };
    private static readonly bool[] SecondOnly = { false, true };
    private static readonly bool[] BothOfTwo = { true, true };

    public static TheoryData<TileRead> OnePartMissing { get; } = new()
    {
        UnderTwentyOnes with { Label = null },
        UnderTwentyOnes with { Opponent = string.Empty },
        UnderTwentyOnes with { Venue = "   " },
        UnderTwentyOnes with { Days = null },
        UnderTwentyOnes with { Date = "\t" },
    };

    public static TheoryData<TileRead> OtherPartMissing { get; } = new()
    {
        UnderTwentyOnes with { Label = null },
        UnderTwentyOnes with { Opponent = string.Empty },
        UnderTwentyOnes with { Venue = "   " },
        UnderTwentyOnes with { Days = "[%days]" },
    };

    [Fact]
    [Trait("req", "REQ-FIX-03")]
    public void FullReadIsShown()
    {
        Assert.True(TileRules.IsFull(UnderTwentyOnes));
    }

    [Fact]
    [Trait("req", "REQ-FIX-03")]
    public void NoReadIsNotShown()
    {
        Assert.False(TileRules.IsFull(null));
    }

    [Theory]
    [Trait("req", "REQ-FIX-03")]
    [MemberData(nameof(OnePartMissing))]
    public void EmptyReadIsNotShown(TileRead read)
    {
        Assert.False(TileRules.IsFull(read));
    }

    [Theory]
    [Trait("req", "REQ-FIX-03")]
    [InlineData("[%date#1-short]")]
    [InlineData("Sat [%date#1-short]")]
    public void ATextTheGameDidNotFillIsNotShown(string date)
    {
        // The game's own placeholder left in a text means the value never came in.
        Assert.False(TileRules.IsFull(UnderTwentyOnes with { Date = date }));
        Assert.False(TileRules.IsFull(UnderTwentyOnes with { Opponent = date }));
    }

    [Fact]
    [Trait("req", "REQ-FIX-03")]
    public void ABracketAloneIsAText()
    {
        Assert.True(TileRules.IsFull(UnderTwentyOnes with { Opponent = "[A] U21s" }));
    }

    [Fact]
    [Trait("req", "REQ-FIX-03")]
    public void NoReadsShowNothing()
    {
        bool[] shown = { true, true, true };

        TileRules.Visible(new TileRead?[] { null, null, null }, shown);

        Assert.Equal(NoneOfThree, shown);
    }

    [Fact]
    [Trait("req", "REQ-FIX-03")]
    public void SameTeamTwiceShowsOnce()
    {
        bool[] shown = new bool[3];

        TileRules.Visible(new TileRead?[] { UnderTwentyOnes, UnderTwentyOnes, UnderEighteens }, shown);

        Assert.Equal(FirstAndLast, shown);
    }

    [Fact]
    [Trait("req", "REQ-FIX-03")]
    public void AnEqualCopyCountsAsTheSameTeam()
    {
        bool[] shown = new bool[2];
        TileRead copy = new("Under 21s", "COV U21s", "A", "In 4 days", "12/08/26");

        TileRules.Visible(new TileRead?[] { UnderTwentyOnes, copy }, shown);

        Assert.Equal(FirstOnly, shown);
    }

    [Fact]
    [Trait("req", "REQ-FIX-03")]
    public void ADuplicateOfAHiddenReadIsJudgedOnItsOwn()
    {
        bool[] shown = new bool[2];
        TileRead partial = UnderTwentyOnes with { Date = null };

        TileRules.Visible(new TileRead?[] { partial, UnderTwentyOnes }, shown);

        Assert.Equal(SecondOnly, shown);
    }

    [Theory]
    [Trait("req", "REQ-FIX-03")]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    public void ReadsThatDifferInAnyPartBothShow(int part)
    {
        bool[] shown = new bool[2];
        TileRead other = part switch
        {
            0 => UnderTwentyOnes with { Label = "Under 23s" },
            1 => UnderTwentyOnes with { Opponent = "CHE U21s" },
            2 => UnderTwentyOnes with { Venue = "H" },
            3 => UnderTwentyOnes with { Days = "In 5 days" },
            _ => UnderTwentyOnes with { Date = "13/08/26" },
        };

        TileRules.Visible(new TileRead?[] { UnderTwentyOnes, other }, shown);

        Assert.Equal(BothOfTwo, shown);
    }

    [Fact]
    [Trait("req", "REQ-FIX-03")]
    public void PartsCompareByExactText()
    {
        bool[] shown = new bool[2];

        TileRules.Visible(new TileRead?[] { UnderTwentyOnes, UnderTwentyOnes with { Opponent = "cov u21s" } }, shown);

        Assert.Equal(BothOfTwo, shown);
    }

    [Theory]
    [Trait("req", "REQ-FIX-03")]
    [InlineData(2)]
    [InlineData(4)]
    public void WrongLengthThrows(int length)
    {
        _ = Assert.Throws<ArgumentException>(() => TileRules.Visible(new TileRead?[] { UnderTwentyOnes, null, null }, new bool[length]));
    }

    [Fact]
    [Trait("req", "REQ-FIX-03")]
    public void NullArgumentsThrow()
    {
        _ = Assert.Throws<ArgumentNullException>(() => TileRules.Visible(null!, Array.Empty<bool>()));
        _ = Assert.Throws<ArgumentNullException>(() => TileRules.Visible(Array.Empty<TileRead?>(), null!));
    }

    [Theory]
    [Trait("req", "REQ-FIX-02")]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("[%date#1-short_day_month]")]
    [InlineData("Wed [%date#1-short_day_month]")]
    public void ADateThatNeverFilledIsTheOnlyTextMissing(string? date)
    {
        Assert.True(TileRules.DateOnlyMissing(UnderTwentyOnes with { Date = date }));
    }

    [Theory]
    [Trait("req", "REQ-FIX-02")]
    [MemberData(nameof(OtherPartMissing))]
    public void ADateMissingWithAnotherTextIsNotTheOnlyTextMissing(TileRead read)
    {
        // A team with no next match should leave its opponent, venue and date empty together;
        // that has not been seen in game.
        Assert.False(TileRules.DateOnlyMissing(read with { Date = null }));
    }

    [Fact]
    [Trait("req", "REQ-FIX-02")]
    public void AFullReadOrNoReadHasNoDateMissing()
    {
        Assert.False(TileRules.DateOnlyMissing(UnderTwentyOnes));
        Assert.False(TileRules.DateOnlyMissing(null));
    }

    [Fact]
    [Trait("req", "REQ-PERF-01")]
    public void DateOnlyMissingAllocatesNothing()
    {
        TileRead read = UnderTwentyOnes with { Date = "[%date#1-short_day_month]" };
        _ = TileRules.DateOnlyMissing(read);

        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 100; i++)
        {
            _ = TileRules.DateOnlyMissing(read);
        }

        Assert.Equal(before, GC.GetAllocatedBytesForCurrentThread());
    }

    [Fact]
    [Trait("req", "REQ-PERF-01")]
    public void VisibleAllocatesNothing()
    {
        TileRead?[] reads = { UnderTwentyOnes, UnderTwentyOnes, UnderEighteens };
        bool[] shown = new bool[3];
        TileRules.Visible(reads, shown);

        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 100; i++)
        {
            TileRules.Visible(reads, shown);
        }

        Assert.Equal(before, GC.GetAllocatedBytesForCurrentThread());
    }
}
