// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core.MergedTechnicals;

using Xunit;

namespace T7UI.Core.Tests.MergedTechnicals;

public sealed class MergeLoopGuardTests
{
    [Fact]
    [Trait("req", "REQ-PLAYER-01")]
    public void FastBrowsingWithNewDataEachTimeNeverStops()
    {
        MergeLoopGuard guard = new();

        // Holding the next-player key or sweeping the hover tooltip: a new player every 50 ms.
        for (int i = 0; i < 2000; i++)
        {
            Assert.False(guard.OnBind(repeat: false, now: i * 0.05f));
        }

        Assert.False(guard.Stopped);
    }

    [Fact]
    [Trait("req", "REQ-PLAYER-01")]
    public void NewDataChangesSoonAfterTheMergeNeverStop()
    {
        MergeLoopGuard guard = new();

        for (int i = 0; i < 100; i++)
        {
            Assert.False(guard.OnChange(newData: true, now: i + 0.1f, shownAt: i));
        }

        Assert.False(guard.Stopped);
    }

    [Fact]
    [Trait("req", "REQ-CORE-03")]
    public void ARealBindLoopStops()
    {
        MergeLoopGuard guard = new();

        for (int i = 1; i < MergeLoopGuard.MaxRepeatBinds; i++)
        {
            Assert.False(guard.OnBind(repeat: true, now: i * 0.1f));
        }

        Assert.True(guard.OnBind(repeat: true, now: MergeLoopGuard.MaxRepeatBinds * 0.1f));
        Assert.True(guard.Stopped);
        Assert.Equal(MergeLoopGuard.RepeatReason, guard.Reason);
    }

    [Fact]
    [Trait("req", "REQ-PLAYER-01")]
    public void ANewDataBindOrASlowRepeatBreaksTheStreak()
    {
        MergeLoopGuard guard = new();
        for (int i = 1; i < MergeLoopGuard.MaxRepeatBinds; i++)
        {
            _ = guard.OnBind(true, i * 0.1f);
        }

        Assert.False(guard.OnBind(repeat: false, now: 1.0f));
        Assert.False(guard.OnBind(repeat: true, now: 1.1f));
        for (int i = 1; i < MergeLoopGuard.MaxRepeatBinds; i++)
        {
            Assert.False(guard.OnBind(true, 10f + (i * (MergeLoopGuard.RepeatSeconds + 0.1f))));
        }

        Assert.False(guard.Stopped);
    }

    [Fact]
    [Trait("req", "REQ-CORE-03")]
    public void ChangesThatUndoTheMergeSoonAfterItShowsStop()
    {
        MergeLoopGuard guard = new();

        Assert.False(guard.OnChange(newData: false, now: 1f, shownAt: 0.5f));
        Assert.False(guard.OnChange(newData: false, now: 2f, shownAt: 1.5f));
        Assert.True(guard.OnChange(newData: false, now: 3f, shownAt: 2.5f));
        Assert.Equal(MergeLoopGuard.UndoReason, guard.Reason);
    }

    [Fact]
    [Trait("req", "REQ-PLAYER-01")]
    public void ALateUndoOrANewDataChangeBreaksTheUndoStreak()
    {
        MergeLoopGuard guard = new();
        _ = guard.OnChange(false, 1f, 0.5f);
        _ = guard.OnChange(false, 2f, 1.5f);

        Assert.False(guard.OnChange(false, 10f, 10f - MergeLoopGuard.SoonAfterShownSeconds));
        _ = guard.OnChange(false, 11f, 10.5f);
        Assert.False(guard.OnChange(true, 12f, 11.5f));
        Assert.False(guard.OnChange(false, 13f, 12.5f));
        Assert.False(guard.Stopped);
    }

    [Fact]
    [Trait("req", "REQ-PLAYER-01")]
    public void AStoppedPairTriesAgainAfterTheQuietSpell()
    {
        MergeLoopGuard guard = Stopped(at: 1f);

        Assert.False(guard.TryRetry(1f + MergeLoopGuard.QuietSeconds - 0.1f));
        Assert.False(guard.OnBind(true, 2.5f));
        Assert.False(guard.TryRetry(2.5f + MergeLoopGuard.QuietSeconds - 0.1f));
        Assert.True(guard.TryRetry(2.5f + MergeLoopGuard.QuietSeconds + 0.1f));
        Assert.False(guard.Stopped);
        Assert.Null(guard.Reason);
        Assert.Equal(1, guard.Retries);
        Assert.False(guard.TryRetry(100f));
    }

    [Fact]
    [Trait("req", "REQ-CORE-03")]
    public void TriesAgainAreBoundedPerPanelVisit()
    {
        MergeLoopGuard guard = new();
        float now = 0f;
        for (int retry = 0; retry < MergeLoopGuard.MaxRetries; retry++)
        {
            now = Loop(guard, now);
            Assert.True(guard.Stopped);
            now += MergeLoopGuard.QuietSeconds + 0.1f;
            Assert.True(guard.TryRetry(now));
        }

        now = Loop(guard, now);
        Assert.True(guard.Stopped);
        Assert.False(guard.CanRetry);
        Assert.False(guard.TryRetry(now + 1000f));
        Assert.Equal(MergeLoopGuard.MaxRetries, guard.Retries);
    }

    [Fact]
    [Trait("req", "REQ-PLAYER-01")]
    public void WhileStoppedBindsAndChangesDoNotStopAgain()
    {
        MergeLoopGuard guard = Stopped(at: 1f);

        Assert.False(guard.OnBind(true, 1.1f));
        Assert.False(guard.OnChange(false, 1.2f, 1.1f));
        Assert.True(guard.Stopped);
        Assert.Equal(MergeLoopGuard.RepeatReason, guard.Reason);
    }

    private static MergeLoopGuard Stopped(float at)
    {
        MergeLoopGuard guard = new();
        _ = Loop(guard, at - (MergeLoopGuard.MaxRepeatBinds * 0.01f));
        return guard;
    }

    // Repeat binds every 10 ms until the guard stops; returns the time of the last one.
    private static float Loop(MergeLoopGuard guard, float start)
    {
        float now = start;
        for (int i = 0; i < MergeLoopGuard.MaxRepeatBinds; i++)
        {
            now += 0.01f;
            _ = guard.OnBind(true, now);
        }

        return now;
    }
}
