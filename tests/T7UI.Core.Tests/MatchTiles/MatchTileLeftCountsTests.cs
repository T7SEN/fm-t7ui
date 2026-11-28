// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core.MatchTiles;

using Xunit;

namespace T7UI.Core.Tests.MatchTiles;

public sealed class MatchTileLeftCountsTests
{
    private static readonly IntPtr TileA = new(100);
    private static readonly IntPtr TileB = new(200);
    private static readonly IntPtr TileC = new(300);

    [Fact]
    [Trait("req", "REQ-HEALTH-05")]
    public void EveryTileIsCountedNotOnlyTheFirst()
    {
        MatchTileLeftCounts counts = new(16);
        Assert.True(counts.Note(MatchTileLeft.UnknownShape, TileA));
        Assert.True(counts.Note(MatchTileLeft.UnknownShape, TileB));
        Assert.True(counts.Note(MatchTileLeft.UnknownShape, TileC));

        Assert.Equal(3, counts.Take(MatchTileLeft.UnknownShape));
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-05")]
    public void ATileLookedAtAgainIsCountedOnce()
    {
        MatchTileLeftCounts counts = new(16);
        Assert.True(counts.Note(MatchTileLeft.NotConditionPath, TileA));
        Assert.False(counts.Note(MatchTileLeft.NotConditionPath, TileA));
        Assert.True(counts.Note(MatchTileLeft.NotConditionPath, TileB));

        Assert.Equal(2, counts.Take(MatchTileLeft.NotConditionPath));
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-05")]
    public void ReasonsAreCountedApart()
    {
        MatchTileLeftCounts counts = new(16);
        _ = counts.Note(MatchTileLeft.NoContent, TileA);
        _ = counts.Note(MatchTileLeft.NoIcon, TileA);
        _ = counts.Note(MatchTileLeft.NoIcon, TileB);

        Assert.Equal(1, counts.Take(MatchTileLeft.NoContent));
        Assert.Equal(2, counts.Take(MatchTileLeft.NoIcon));
        Assert.Equal(0, counts.Take(MatchTileLeft.BookFull));
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-05")]
    public void TakingAReasonStartsItAgain()
    {
        MatchTileLeftCounts counts = new(16);
        _ = counts.Note(MatchTileLeft.UnknownShape, TileA);
        _ = counts.Note(MatchTileLeft.NoIcon, TileB);
        Assert.Equal(1, counts.Take(MatchTileLeft.UnknownShape));

        Assert.Equal(0, counts.Take(MatchTileLeft.UnknownShape));
        Assert.True(counts.HasAny);
        Assert.Equal(1, counts.Take(MatchTileLeft.NoIcon));
        Assert.False(counts.HasAny);

        // The next report counts the same tile again.
        Assert.True(counts.Note(MatchTileLeft.UnknownShape, TileA));
        Assert.Equal(1, counts.Take(MatchTileLeft.UnknownShape));
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-05")]
    public void AMissingPointerIsAlwaysCounted()
    {
        MatchTileLeftCounts counts = new(16);
        Assert.True(counts.Note(MatchTileLeft.BookFull, IntPtr.Zero));
        Assert.True(counts.Note(MatchTileLeft.BookFull, IntPtr.Zero));

        Assert.Equal(2, counts.Take(MatchTileLeft.BookFull));
    }

    [Fact]
    [Trait("req", "REQ-PERF-01")]
    public void BeyondTheLimitTilesAreCountedWithoutBeingRemembered()
    {
        MatchTileLeftCounts counts = new(2);
        Assert.True(counts.Note(MatchTileLeft.NoContent, TileA));
        Assert.True(counts.Note(MatchTileLeft.NoContent, TileB));
        Assert.True(counts.Note(MatchTileLeft.NoContent, TileC));
        Assert.True(counts.Note(MatchTileLeft.NoContent, TileC));
        Assert.False(counts.Note(MatchTileLeft.NoContent, TileA));

        Assert.Equal(4, counts.Take(MatchTileLeft.NoContent));
    }

    [Fact]
    [Trait("req", "REQ-CORE-08")]
    public void ClearForgetsEverything()
    {
        MatchTileLeftCounts counts = new(16);
        _ = counts.Note(MatchTileLeft.NoContent, TileA);
        _ = counts.Note(MatchTileLeft.BookFull, TileB);
        counts.Clear();

        Assert.False(counts.HasAny);
        Assert.Equal(0, counts.Take(MatchTileLeft.NoContent));
        Assert.True(counts.Note(MatchTileLeft.NoContent, TileA));
    }

    [Fact]
    [Trait("req", "REQ-CORE-05")]
    public void AnUnknownReasonIsIgnored()
    {
        MatchTileLeftCounts counts = new(16);
        Assert.False(counts.Note((MatchTileLeft)99, TileA));
        Assert.Equal(0, counts.Take((MatchTileLeft)99));
        Assert.False(counts.HasAny);
    }

    [Fact]
    [Trait("req", "REQ-PERF-01")]
    public void ALimitBelowOneIsRefused()
    {
        _ = Assert.Throws<ArgumentOutOfRangeException>(() => new MatchTileLeftCounts(0));
    }
}
