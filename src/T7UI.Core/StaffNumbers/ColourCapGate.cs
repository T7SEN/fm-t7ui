// SPDX-License-Identifier: GPL-3.0-only
namespace T7UI.Core.StaffNumbers;

/// <summary>
/// When a full colour cache may look for room again (REQ-PERF-01, REQ-COL-02). Without it a full
/// cache would scan every link for each new number inside the game's value callback. One purge
/// that finds no room marks it full; it looks again only after links were let go (a table left
/// the screen, the loose cells were forgotten, a feature was switched off) or at most once every
/// <see cref="RetryFrames"/> frames at the frame step. Not thread safe; main thread only.
/// </summary>
public sealed class ColourCapGate
{
    private int _frames;

    public ColourCapGate(int retryFrames)
    {
        if (retryFrames <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(retryFrames), retryFrames, "The interval must be positive.");
        }

        RetryFrames = retryFrames;
    }

    /// <summary>Frame steps between two retries while full.</summary>
    public int RetryFrames { get; }

    /// <summary>True after a purge found no room, until links are let go or a frame retry finds room.</summary>
    public bool Full { get; private set; }

    /// <summary>A purge found no room: new numbers keep the game's colour without another scan.</summary>
    public void MarkFull()
    {
        Full = true;
        _frames = 0;
    }

    /// <summary>Links were let go: the next number at the limit may purge once more.</summary>
    public void Release()
    {
        Full = false;
        _frames = 0;
    }

    /// <summary>One frame step. True at most once every <see cref="RetryFrames"/> steps while full: the caller purges then.</summary>
    public bool Tick()
    {
        if (!Full)
        {
            return false;
        }

        _frames++;
        if (_frames < RetryFrames)
        {
            return false;
        }

        _frames = 0;
        return true;
    }
}
