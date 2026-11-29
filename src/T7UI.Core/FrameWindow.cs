// SPDX-License-Identifier: GPL-3.0-only
using System.Globalization;

namespace T7UI.Core;

/// <summary>
/// Collects frame times over a fixed number of frames and gives one summary line per full
/// window, for the frame-time check (REQ-PERF-01).
/// </summary>
public sealed class FrameWindow
{
    private readonly int _frames;
    private int _count;
    private double _sumMs;
    private double _worstMs;

    public FrameWindow(int frames)
    {
        if (frames <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(frames), frames, "A window needs at least one frame.");
        }

        _frames = frames;
    }

    /// <summary>
    /// Adds one frame time in milliseconds. Returns the summary line when the window is full,
    /// then starts a new window; returns null otherwise.
    /// </summary>
    public string? Add(double frameMs)
    {
        _count++;
        _sumMs += frameMs;
        if (frameMs > _worstMs)
        {
            _worstMs = frameMs;
        }

        if (_count < _frames)
        {
            return null;
        }

        string line = string.Format(
            CultureInfo.InvariantCulture,
            "T7UI frames: avg {0:F2} ms, worst {1:F2} ms over {2}",
            _sumMs / _count,
            _worstMs,
            LogText.Count(_count, "frame"));
        Reset();
        return line;
    }

    /// <summary>Drops a part-filled window, for example when the timer is switched off.</summary>
    public void Reset()
    {
        _count = 0;
        _sumMs = 0;
        _worstMs = 0;
    }
}
