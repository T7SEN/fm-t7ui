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
        Assert.False(watch.Step(null));
        Assert.Null(watch.HasMatch);
    }

    [Fact]
    [Trait("req", "REQ-FIX-03")]
    public void ATextMeansAMatchAtOnce()
    {
        MatchWatch watch = new();

        _ = watch.Step("A");

        Assert.True(watch.HasMatch);
    }

    [Fact]
    [Trait("req", "REQ-FIX-03")]
    public void EveryThirdStepAsksForANewBind()
    {
        MatchWatch watch = new();

        Assert.Equal(EveryThird, Enumerable.Range(0, 6).Select(_ => watch.Step("A")));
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

        _ = watch.Step("A");

        Assert.True(watch.HasMatch);
    }

    private static void Steps(MatchWatch watch, string? text, int count)
    {
        for (int i = 0; i < count; i++)
        {
            _ = watch.Step(text);
        }
    }
}
