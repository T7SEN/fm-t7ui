// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core.TeamFixtures;

using Xunit;

namespace T7UI.Core.Tests.TeamFixtures;

public sealed class TileFitTests
{
    private static readonly bool[] OneSlot = { true };
    private static readonly bool[] BothOfTwo = { true, true };
    private static readonly bool[] FirstOfTwo = { true, false };
    private static readonly bool[] SecondOfTwo = { false, true };
    private static readonly bool[] AllThree = { true, true, true };
    private static readonly bool[] NoneOfThree = { false, false, false };
    private static readonly bool[] FirstOnly = { true, false, false };
    private static readonly bool[] MiddleOnly = { false, true, false };
    private static readonly bool[] LastOnly = { false, false, true };
    private static readonly bool[] FirstTwo = { true, true, false };
    private static readonly bool[] FirstAndLast = { true, false, true };

    [Fact]
    [Trait("req", "REQ-FIX-04")]
    public void MeasuredShowsTheFirstKeptRowsThatFit()
    {
        bool[] show = new bool[3];

        TileFit.Show(measured: true, fit: 1, FirstAndLast, LastOnly, show);

        Assert.Equal(FirstOnly, show);
    }

    [Fact]
    [Trait("req", "REQ-FIX-04")]
    public void MeasuredWithRoomForAllShowsEveryKeptTile()
    {
        bool[] show = new bool[3];

        TileFit.Show(measured: true, fit: 5, FirstAndLast, MiddleOnly, show);

        Assert.Equal(FirstAndLast, show);
    }

    [Fact]
    [Trait("req", "REQ-FIX-04")]
    public void MeasuredWithNoRoomShowsNothing()
    {
        bool[] show = { true, true, true };

        TileFit.Show(measured: true, fit: 0, AllThree, AllThree, show);

        Assert.Equal(NoneOfThree, show);
    }

    [Fact]
    [Trait("req", "REQ-FIX-03")]
    public void NotMeasuredHidesAShownTileThatIsNoLongerKept()
    {
        bool[] show = new bool[2];

        TileFit.Show(measured: false, fit: 2, SecondOfTwo, BothOfTwo, show);

        Assert.Equal(SecondOfTwo, show);
    }

    [Fact]
    [Trait("req", "REQ-FIX-04")]
    public void NotMeasuredShowsNoNewTile()
    {
        bool[] show = new bool[2];

        TileFit.Show(measured: false, fit: 2, BothOfTwo, FirstOfTwo, show);

        Assert.Equal(FirstOfTwo, show);
    }

    [Fact]
    [Trait("req", "REQ-FIX-03")]
    public void NotMeasuredWithNothingKeptHidesEveryTile()
    {
        bool[] show = new bool[3];

        TileFit.Show(measured: false, fit: 0, NoneOfThree, FirstTwo, show);

        Assert.Equal(NoneOfThree, show);
    }

    [Fact]
    [Trait("req", "REQ-FIX-04")]
    public void ListsOfOtherLengthsThrow()
    {
        _ = Assert.Throws<ArgumentException>(() => TileFit.Show(true, 1, OneSlot, BothOfTwo, new bool[1]));
        _ = Assert.Throws<ArgumentException>(() => TileFit.Show(true, 1, OneSlot, OneSlot, new bool[2]));
    }

    [Fact]
    [Trait("req", "REQ-FIX-04")]
    public void NullListsThrow()
    {
        _ = Assert.Throws<ArgumentNullException>(() => TileFit.Show(true, 1, null!, OneSlot, new bool[1]));
        _ = Assert.Throws<ArgumentNullException>(() => TileFit.Show(true, 1, OneSlot, null!, new bool[1]));
        _ = Assert.Throws<ArgumentNullException>(() => TileFit.Show(true, 1, OneSlot, OneSlot, null!));
    }

    [Theory]
    [InlineData(false, new[] { true, false, true }, new[] { false, true, true }, new[] { false, false, true }, true)]
    [InlineData(false, new[] { true, false, false }, new[] { false, true, false }, new[] { false, false, false }, true)]
    [InlineData(true, new[] { true, false, true }, new[] { false, true, true }, new[] { true, false, true }, false)]
    [InlineData(false, new[] { true, false, false }, new[] { true, true, false }, new[] { true, false, false }, false)]
    [InlineData(false, new[] { true, true, false }, new[] { true, false, false }, new[] { true, false, false }, false)]
    [Trait("req", "REQ-FIX-03")]
    public void AStepWaitsOnlyWhileARowThatIsNotReadyReplacesAShownOne(bool ready, bool[] kept, bool[] shownNow, bool[] show, bool waits)
    {
        Assert.Equal(waits, TileFit.Waits(ready, kept, shownNow, show));
    }
}
