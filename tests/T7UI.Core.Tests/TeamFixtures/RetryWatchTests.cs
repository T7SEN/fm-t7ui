// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core.TeamFixtures;

using Xunit;

namespace T7UI.Core.Tests.TeamFixtures;

public sealed class RetryWatchTests
{
    private static readonly int[] TrySteps = { 3, 6, 9, 12, 15, 45, 75 };
    private static readonly TilePart[] None = Array.Empty<TilePart>();
    private static readonly TilePart[] Opponent = { TilePart.Opponent };
    private static readonly TilePart[] Location = { TilePart.OpponentLocation };
    private static readonly TilePart[] Both = { TilePart.Opponent, TilePart.OpponentLocation };

    [Fact]
    [Trait("req", "REQ-FIX-03")]
    public void AnEmptyTextIsTriedAgainAfterThreeSteps()
    {
        RetryWatch watch = new();

        Assert.False(watch.Step(Opponent));
        Assert.False(watch.Step(Opponent));
        Assert.True(watch.Step(Opponent));
        Assert.False(watch.Step(Opponent));
    }

    [Fact]
    [Trait("req", "REQ-FIX-03")]
    public void AFilledTextStartsTheCountAgain()
    {
        RetryWatch watch = new();
        _ = watch.Step(Opponent);
        _ = watch.Step(Opponent);
        _ = watch.Step(None);

        Assert.False(watch.Step(Opponent));
        Assert.False(watch.Step(Opponent));
        Assert.True(watch.Step(Opponent));
    }

    [Fact]
    [Trait("req", "REQ-PERF-01")]
    public void AfterFiveTriesItSlowsDown()
    {
        RetryWatch watch = new();
        List<int> tries = new();
        for (int step = 1; step <= 80; step++)
        {
            if (watch.Step(Location))
            {
                tries.Add(step);
            }
        }

        Assert.Equal(TrySteps, tries);
    }

    [Fact]
    [Trait("req", "REQ-FIX-03")]
    public void ATextThatEmptiesLaterIsTriedFastAgain()
    {
        RetryWatch watch = new();
        for (int step = 1; step <= 25; step++)
        {
            _ = watch.Step(Location);
        }

        Assert.False(watch.Step(Both));
        Assert.False(watch.Step(Both));
        Assert.True(watch.Step(Both));
    }

    [Fact]
    [Trait("req", "REQ-FIX-05")]
    public void OnlyATryWithATextNotTriedBeforeIsNew()
    {
        RetryWatch watch = new();
        Assert.True(TryAgain(watch, Location));
        Assert.False(TryAgain(watch, Location));
        Assert.True(TryAgain(watch, Both));
        _ = watch.Step(None);
        Assert.False(TryAgain(watch, Opponent));
    }

    // Steps up to the next try, then says whether that try had a new text.
    private static bool TryAgain(RetryWatch watch, TilePart[] empty)
    {
        while (!watch.Step(empty))
        {
        }

        return watch.IsNew;
    }
}
