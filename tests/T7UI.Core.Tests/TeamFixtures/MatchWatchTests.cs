// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core.TeamFixtures;

using Xunit;

namespace T7UI.Core.Tests.TeamFixtures;

public sealed class MatchWatchTests
{
    private static readonly bool[] EveryThird = { false, false, true, false, false, true };

    [Fact]
    [Trait("req", "REQ-FIX-03")]
    public void NothingIsKnownBeforeTheFirstText()
    {
        MatchWatch watch = new();

        Assert.Null(watch.HasMatch);
        Assert.False(watch.Step(null, null));
        Assert.Null(watch.HasMatch);
    }

    [Fact]
    [Trait("req", "REQ-FIX-03")]
    public void ATextMeansAMatchAtOnce()
    {
        MatchWatch watch = new();

        _ = watch.Step("A", "Today");

        Assert.True(watch.HasMatch);
    }

    [Fact]
    [Trait("req", "REQ-FIX-03")]
    public void EveryThirdStepAsksForANewBind()
    {
        MatchWatch watch = new();

        Assert.Equal(EveryThird, Enumerable.Range(0, 6).Select(_ => watch.Step("A", "Today")));
    }

    [Fact]
    [Trait("req", "REQ-FIX-03")]
    public void TwoEmptyBindsInARowMeanNoMatch()
    {
        MatchWatch watch = new();
        Steps(watch, "A", 3);

        Steps(watch, string.Empty, 5);
        Assert.True(watch.HasMatch);

        Steps(watch, string.Empty, 1);
        Assert.False(watch.HasMatch);
    }

    [Fact]
    [Trait("req", "REQ-FIX-03")]
    public void OneEmptyBindBetweenTwoMatchesKeepsTheMatch()
    {
        MatchWatch watch = new();
        Steps(watch, "A", 3);
        Steps(watch, null, 3);
        Steps(watch, "A", 3);
        Steps(watch, null, 3);

        Assert.True(watch.HasMatch);
    }

    [Fact]
    [Trait("req", "REQ-FIX-03")]
    public void ANewMatchAfterNoneCountsAtOnce()
    {
        MatchWatch watch = new();
        Steps(watch, null, 6);
        Assert.False(watch.HasMatch);

        _ = watch.Step("A", "Today");

        Assert.True(watch.HasMatch);
    }

    [Fact]
    [Trait("req", "REQ-FIX-03")]
    public void ANewDaysTextAsksForABindAtOnce()
    {
        MatchWatch watch = new();
        Assert.False(watch.Step("A", "Today"));

        // The step after an under 18s' last match (18 May 2036).
        Assert.True(watch.Step("A", "In 138 days"));
    }

    [Fact]
    [Trait("req", "REQ-FIX-03")]
    public void AFirstOrEmptyDaysTextIsNoChange()
    {
        MatchWatch watch = new();

        Assert.False(watch.Step("A", "Today"));
        Assert.False(watch.Step("A", string.Empty));
        Assert.True(watch.Step("A", "Today"));

        // The third step always asks; these two show that the empty text was not remembered.
        Assert.False(watch.Step("A", "Today"));
        Assert.False(watch.Step("A", null));
    }

    [Fact]
    [Trait("req", "REQ-FIX-03")]
    public void DaysThatChangeEveryStepDoNotHoldUpTheAnswer()
    {
        // On a holiday the days go by fast, so the text could change at every step.
        MatchWatch watch = new();
        _ = watch.Step("A", "Today");

        for (int day = 138; day < 143; day++)
        {
            Assert.True(watch.HasMatch);
            _ = watch.Step(string.Empty, "In " + day + " days");
        }

        Assert.False(watch.HasMatch);
    }

    private static void Steps(MatchWatch watch, string? text, int count)
    {
        for (int i = 0; i < count; i++)
        {
            _ = watch.Step(text, "Today");
        }
    }
}
