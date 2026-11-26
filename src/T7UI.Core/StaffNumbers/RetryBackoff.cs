// SPDX-License-Identifier: GPL-3.0-only
namespace T7UI.Core.StaffNumbers;

/// <summary>
/// Spaces out a costly lookup that keeps failing (REQ-PERF-01): at most one attempt per
/// interval, and each failure doubles the interval up to a cap, so a game object that a patch
/// renamed costs less and less instead of a hitch every couple of seconds. Time is counted in
/// frames by the caller. Main thread only.
/// </summary>
public sealed class RetryBackoff
{
    private readonly int _first;
    private readonly int _max;
    private int _last;
    private bool _tried;
    private bool _capReported;

    public RetryBackoff(int firstInterval, int maxInterval)
    {
        if (firstInterval <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(firstInterval), firstInterval, "The first interval must be at least one frame.");
        }

        if (maxInterval < firstInterval)
        {
            throw new ArgumentOutOfRangeException(nameof(maxInterval), maxInterval, "The cap must not be below the first interval.");
        }

        _first = firstInterval;
        _max = maxInterval;
        Interval = firstInterval;
    }

    /// <summary>The frames that must pass after an attempt before the next one.</summary>
    public int Interval { get; private set; }

    /// <summary>True when an attempt may run now: none ran yet, or the interval has passed. Records the attempt.</summary>
    public bool TryStart(int now)
    {
        if (_tried && unchecked(now - _last) < Interval)
        {
            return false;
        }

        _tried = true;
        _last = now;
        return true;
    }

    /// <summary>The attempt failed: the next interval doubles, up to the cap. True the first time the cap is reached.</summary>
    public bool Fail()
    {
        Interval = Interval >= _max / 2 ? _max : Interval * 2;
        if (Interval < _max || _capReported)
        {
            return false;
        }

        _capReported = true;
        return true;
    }

    /// <summary>The thing worked: a later failure starts again from the first interval.</summary>
    public void Succeed()
    {
        Interval = _first;
    }

    /// <summary>Forgets every attempt, so the next one is due at once.</summary>
    public void Reset()
    {
        _tried = false;
        Interval = _first;
    }
}
