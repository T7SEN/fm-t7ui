// SPDX-License-Identifier: GPL-3.0-only
namespace T7UI.Core.MatchTiles;

/// <summary>
/// How many tiles kept the game's look for each reason since the last report (REQ-MATCH-01,
/// REQ-HEALTH-05). A tile is counted once per reason however often it is looked at, by its
/// native pointer; IntPtr.Zero is always counted. Bounded: at most keyLimit tiles are remembered
/// per reason, and beyond that each note is counted without being remembered. Taking a reason's
/// count starts that reason again from 0, so the plugin logs the real count once per report (the
/// end of a walk, a list leaving the screen, a switch-off), never per frame. Main thread only.
/// </summary>
public sealed class MatchTileLeftCounts
{
    private const int ReasonCount = (int)MatchTileLeft.BookFull + 1;

    private readonly int _keyLimit;
    private readonly int[] _counts = new int[ReasonCount];
    private readonly HashSet<IntPtr>[] _seen = new HashSet<IntPtr>[ReasonCount];

    /// <summary>The limit must be at least 1, else ArgumentOutOfRangeException.</summary>
    public MatchTileLeftCounts(int keyLimit)
    {
        if (keyLimit < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(keyLimit), keyLimit, "The limit must be at least 1.");
        }

        _keyLimit = keyLimit;
        for (int i = 0; i < ReasonCount; i++)
        {
            _seen[i] = new HashSet<IntPtr>();
        }
    }

    /// <summary>True when any reason has a count to report.</summary>
    public bool HasAny
    {
        get
        {
            for (int i = 0; i < ReasonCount; i++)
            {
                if (_counts[i] > 0)
                {
                    return true;
                }
            }

            return false;
        }
    }

    /// <summary>Notes that a tile kept the game's look for a reason; true when it was counted (not seen for this reason since the last report). An unknown reason is ignored.</summary>
    public bool Note(MatchTileLeft reason, IntPtr tile)
    {
        int index = (int)reason;
        if (index < 0 || index >= ReasonCount)
        {
            return false;
        }

        HashSet<IntPtr> seen = _seen[index];
        if (tile != IntPtr.Zero)
        {
            if (seen.Contains(tile))
            {
                return false;
            }

            if (seen.Count < _keyLimit)
            {
                _ = seen.Add(tile);
            }
        }

        _counts[index]++;
        return true;
    }

    /// <summary>The count of a reason since the last report; the reason then starts again from 0.</summary>
    public int Take(MatchTileLeft reason)
    {
        int index = (int)reason;
        if (index < 0 || index >= ReasonCount)
        {
            return 0;
        }

        int count = _counts[index];
        _counts[index] = 0;
        _seen[index].Clear();
        return count;
    }

    /// <summary>Forgets every count and tile.</summary>
    public void Clear()
    {
        for (int i = 0; i < ReasonCount; i++)
        {
            _counts[i] = 0;
            _seen[i].Clear();
        }
    }
}
