// SPDX-License-Identifier: GPL-3.0-only
namespace T7UI.Core.MergedTechnicals;

/// <summary>
/// The loop guard of one pair while it is on screen (REQ-PLAYER-01, REQ-CORE-03). Pure: the
/// caller says what the game did, with the time in seconds. Only what can feed a loop counts:
/// a bind that hands a list the same items it already had (or T7UI's own merged list), and a
/// change by another route that brings no new data (the game put its items back, or changed
/// T7UI's list). A bind or change with new data, such as the next player while browsing fast,
/// never counts and breaks a streak. A stopped pair tries again after a quiet spell with no bind
/// or change, a bounded number of times per panel visit (the guard lives as long as the pair).
/// </summary>
public sealed class MergeLoopGuard
{
    /// <summary>Repeat binds in a row, each within <see cref="RepeatSeconds"/> of the one before, that stop the pair.</summary>
    public const int MaxRepeatBinds = 10;

    /// <summary>The longest gap between two repeat binds of one streak.</summary>
    public const float RepeatSeconds = 0.5f;

    /// <summary>Changes without new data in a row, each soon after the merge showed, that stop the pair.</summary>
    public const int MaxUndos = 3;

    /// <summary>How soon after the merge showed a change counts.</summary>
    public const float SoonAfterShownSeconds = 2f;

    /// <summary>The quiet spell, with no bind or change, before a stopped pair tries again.</summary>
    public const float QuietSeconds = 2f;

    /// <summary>The most times a stopped pair tries again while it is on screen.</summary>
    public const int MaxRetries = 3;

    /// <summary>The reason when the game kept handing the lists the same items.</summary>
    public const string RepeatReason = "the game kept giving the lists the same items again, more than twice a second";

    /// <summary>The reason when the game kept undoing the merge.</summary>
    public const string UndoReason = "the game kept putting its own items back soon after each merge";

    private float _lastActivity = -1f;
    private float _lastRepeat = -1f;
    private int _repeats;
    private int _undos;

    /// <summary>True while the pair is left as the game shows it because of a loop.</summary>
    public bool Stopped { get; private set; }

    /// <summary>Why the guard stopped the pair, else null.</summary>
    public string? Reason { get; private set; }

    /// <summary>How often the pair tried again after a stop.</summary>
    public int Retries { get; private set; }

    /// <summary>True when a stopped pair may still try again after a quiet spell.</summary>
    public bool CanRetry => Stopped && Retries < MaxRetries;

    /// <summary>
    /// The game gave either list items. <paramref name="repeat"/>: the same items the list
    /// already had, or T7UI's own list. True when this bind stops the pair (the caller gives the
    /// game's lists back). While stopped a bind only delays the next try.
    /// </summary>
    public bool OnBind(bool repeat, float now)
    {
        _lastActivity = now;
        if (Stopped)
        {
            return false;
        }

        if (!repeat)
        {
            _repeats = 0;
            _lastRepeat = -1f;
            return false;
        }

        _repeats = _lastRepeat >= 0f && now - _lastRepeat < RepeatSeconds ? _repeats + 1 : 1;
        _lastRepeat = now;
        return _repeats >= MaxRepeatBinds && Stop(RepeatReason);
    }

    /// <summary>
    /// The game changed a shown merge by a route the patch does not see.
    /// <paramref name="newData"/>: it brought items the pair did not have. True when this change
    /// stops the pair. While stopped a change only delays the next try.
    /// </summary>
    public bool OnChange(bool newData, float now, float shownAt)
    {
        _lastActivity = now;
        if (Stopped)
        {
            return false;
        }

        if (newData || now - shownAt >= SoonAfterShownSeconds)
        {
            _undos = 0;
            return false;
        }

        _undos++;
        return _undos >= MaxUndos && Stop(UndoReason);
    }

    /// <summary>
    /// Frame step for a stopped pair: true once a quiet spell has passed since the last bind or
    /// change and a try is left; the guard then starts counting afresh and the caller starts the
    /// pair again.
    /// </summary>
    public bool TryRetry(float now)
    {
        if (!CanRetry || now - _lastActivity < QuietSeconds)
        {
            return false;
        }

        Retries++;
        Stopped = false;
        Reason = null;
        _repeats = 0;
        _undos = 0;
        _lastRepeat = -1f;
        return true;
    }

    private bool Stop(string reason)
    {
        Stopped = true;
        Reason = reason;
        return true;
    }
}
