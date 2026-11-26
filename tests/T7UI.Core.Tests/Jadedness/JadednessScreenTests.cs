// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core.Jadedness;

using Xunit;

namespace T7UI.Core.Tests.Jadedness;

public sealed class JadednessScreenTests
{
    [Fact]
    [Trait("req", "REQ-SQUAD-06")]
    public void EachPlayerIsLoggedOncePerScreen()
    {
        JadednessScreen screen = new();
        _ = screen.Open(10);

        Assert.True(screen.TryRecordLine(5, "A", 0));
        Assert.True(screen.IsLogged(5));
        Assert.False(screen.TryRecordLine(5, "A", 0));
        Assert.Equal(1, screen.Logged);
    }

    [Fact]
    [Trait("req", "REQ-SQUAD-06")]
    public void WithoutAnIdentityTheNameStopsRepeats()
    {
        JadednessScreen screen = new();
        _ = screen.Open(10);

        Assert.True(screen.TryRecordLine(0, "A", 0));
        Assert.False(screen.TryRecordLine(0, "A", 0));
        Assert.False(screen.IsLogged(0));
    }

    [Fact]
    [Trait("req", "REQ-SQUAD-06")]
    public void ANewTableStartsANewScreen()
    {
        JadednessScreen screen = new();
        Assert.True(screen.Open(10));
        _ = screen.TryRecordLine(5, "A", 1);

        Assert.False(screen.Open(10));
        Assert.True(screen.Open(11));
        Assert.False(screen.IsLogged(5));
        Assert.Equal(0, screen.Logged);
    }

    [Fact]
    [Trait("req", "REQ-SQUAD-06")]
    public void ANewListLogsEveryoneAgainButKeepsCounts()
    {
        JadednessScreen screen = new();
        _ = screen.Open(10);
        _ = screen.TryRecordLine(5, "A", 0);

        screen.ListChanged();

        Assert.False(screen.IsLogged(5));
        Assert.Equal(1, screen.Logged);
        Assert.Equal(1, screen.ListSets);
    }

    [Fact]
    [Trait("req", "REQ-SQUAD-06")]
    public void SummaryWaitsForPendingReadingsAndComesOnce()
    {
        JadednessScreen screen = new();
        _ = screen.Open(10);
        _ = screen.TryRecordLine(5, "A", 1);

        Assert.True(screen.HasNews);
        Assert.Null(screen.TakeSummary(pending: 2));
        Assert.Equal(
            "T7UI jadedness summary: 1 players logged, 1 with a missing value, 0 cancelled, 0 skipped busy, 0 rows without a key, 0 unbind errors, 0 list sets",
            screen.TakeSummary(pending: 0));
        Assert.False(screen.HasNews);
        Assert.Null(screen.TakeSummary(pending: 0));
    }

    [Fact]
    [Trait("req", "REQ-SQUAD-06")]
    public void CloseReportsAndForgetsTheTable()
    {
        JadednessScreen screen = new();
        _ = screen.Open(10);
        screen.RecordCancelled();
        screen.RecordBusy();
        screen.RecordNoRowKey();
        screen.RecordUnbindError();

        string line = screen.Close();

        Assert.Equal(
            "T7UI jadedness squad table closed: 0 players logged, 0 with a missing value, 1 cancelled, 1 skipped busy, 1 rows without a key, 1 unbind errors, 0 list sets",
            line);
        Assert.False(screen.IsOpen);
        Assert.Null(screen.TakeSummary(0));
    }

    [Fact]
    [Trait("req", "REQ-SQUAD-06")]
    public void TableIdZeroIsRejected()
    {
        JadednessScreen screen = new();

        _ = Assert.Throws<ArgumentOutOfRangeException>(() => screen.Open(0));
    }

    [Fact]
    [Trait("req", "REQ-SQUAD-06")]
    public void IdentityDependsOnEveryPairAndIsNeverZero()
    {
        long a = PlayerIdentity.Finish(PlayerIdentity.Add(PlayerIdentity.Seed, 1, 100));
        long b = PlayerIdentity.Finish(PlayerIdentity.Add(PlayerIdentity.Seed, 1, 101));
        long c = PlayerIdentity.Finish(PlayerIdentity.Add(PlayerIdentity.Seed, 2, 100));

        Assert.NotEqual(a, b);
        Assert.NotEqual(a, c);
        Assert.Equal(a, PlayerIdentity.Finish(PlayerIdentity.Add(PlayerIdentity.Seed, 1, 100)));
        Assert.Equal(1, PlayerIdentity.Finish(0));
    }
}
