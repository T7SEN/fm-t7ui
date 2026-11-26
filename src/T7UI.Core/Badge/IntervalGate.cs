// SPDX-License-Identifier: GPL-3.0-only
namespace T7UI.Core.Badge;

/// <summary>
/// Lets work through at most once per interval, so the badge checks its hosts every half
/// second and searches the UI at most once a second instead of every frame (performance
/// budgets section 3). Times are in seconds from any steady clock. One thread only.
/// </summary>
public sealed class IntervalGate
{
    private readonly double _intervalSeconds;
    private double _next = double.NegativeInfinity;

    /// <summary>A gate whose first call passes.</summary>
    public IntervalGate(double intervalSeconds)
    {
        if (double.IsNaN(intervalSeconds) || intervalSeconds <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(intervalSeconds), "The interval must be above 0.");
        }

        _intervalSeconds = intervalSeconds;
    }

    /// <summary>
    /// True when the interval has passed since the last time it returned true, and starts the
    /// next interval. A clock that went back by more than one interval passes at once.
    /// </summary>
    public bool TryPass(double nowSeconds)
    {
        if (nowSeconds < _next && _next - nowSeconds <= _intervalSeconds)
        {
            return false;
        }

        _next = nowSeconds + _intervalSeconds;
        return true;
    }

    /// <summary>Makes the next call pass.</summary>
    public void Reset()
    {
        _next = double.NegativeInfinity;
    }
}
