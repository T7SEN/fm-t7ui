// SPDX-License-Identifier: GPL-3.0-only
namespace T7UI.Core;

/// <summary>
/// How long a cell or tile whose content is not there yet is looked at every frame. After that a
/// tile is left as the game shows it, and a cell, which may sit in an empty row the player fills
/// later, is looked at once a second. Counted in seconds, so a fast screen gives the game as long as a slow one
/// (REQ-PERF-01).
/// </summary>
public static class PendingWait
{
    /// <summary>The wait, in seconds.</summary>
    public const float Seconds = 10f;

    // The time between two looks once the wait is over.
    private const float SlowLook = 1f;

    // The most one frame adds, so a pause while the game is minimised counts as one slow frame.
    private const float LongestFrame = 0.1f;

    /// <summary>
    /// The clock after one more frame of <paramref name="frameSeconds"/>. The caller keeps one clock
    /// and moves it on every frame while something waits.
    /// </summary>
    public static float Advance(float clock, float frameSeconds)
    {
        return frameSeconds > 0 ? clock + Math.Min(frameSeconds, LongestFrame) : clock;
    }

    /// <summary>True when something first seen at <paramref name="born"/> has waited long enough at <paramref name="now"/>.</summary>
    public static bool IsOver(float born, float now)
    {
        return now - born > Seconds;
    }

    /// <summary>
    /// True when something first seen at <paramref name="born"/> and last checked at
    /// <paramref name="looked"/> should be checked again: every frame during the wait, once a
    /// second after it.
    /// </summary>
    public static bool IsDue(float born, float looked, float now)
    {
        return !IsOver(born, now) || now - looked >= SlowLook;
    }
}
