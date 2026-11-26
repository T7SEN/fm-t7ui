// SPDX-License-Identifier: GPL-3.0-only
namespace T7UI.Core;

/// <summary>
/// Waits for a quiet time after the last change before acting once, because editors save a
/// file in several writes. Mark may be called from any thread; TakeIfDue from one thread.
/// </summary>
public sealed class QuietPeriod
{
    private const long NoMark = long.MinValue;

    private readonly long _quietMs;
    private long _markedAt = NoMark;

    public QuietPeriod(long quietMs)
    {
        _quietMs = quietMs;
    }

    /// <summary>Records a change at the given time in milliseconds.</summary>
    public void Mark(long nowMs)
    {
        _ = Interlocked.Exchange(ref _markedAt, nowMs);
    }

    /// <summary>
    /// True once, when a change was marked and no newer change came within the quiet time.
    /// </summary>
    public bool TakeIfDue(long nowMs)
    {
        long markedAt = Interlocked.Read(ref _markedAt);
        if (markedAt == NoMark || nowMs - markedAt < _quietMs)
        {
            return false;
        }

        // A change marked meanwhile keeps its own mark and is taken on a later call.
        return Interlocked.CompareExchange(ref _markedAt, NoMark, markedAt) == markedAt;
    }
}
