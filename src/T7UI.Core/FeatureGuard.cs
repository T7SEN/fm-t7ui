// SPDX-License-Identifier: GPL-3.0-only
namespace T7UI.Core;

/// <summary>
/// Counts each feature's errors in this session and switches the feature off at the threshold
/// (REQ-CORE-03, REQ-CORE-04; decision D-018: three errors). Safe to call from any thread, and
/// <see cref="IsDisabled"/> never takes a lock, because every hook asks it on every call.
/// </summary>
public sealed class FeatureGuard
{
    /// <summary>Errors in one session that switch a feature off (decision D-018).</summary>
    public const int DefaultThreshold = 3;

    private readonly object _lock = new();
    private readonly Dictionary<string, int> _failures = new(StringComparer.Ordinal);
    private readonly HashSet<string> _disabled = new(StringComparer.Ordinal);

    // Every hook asks IsDisabled on every call. It reads this copy, replaced (never changed) under
    // the lock whenever a feature is switched off, so the answer never needs the lock.
    private volatile HashSet<string>? _disabledSnapshot;

    /// <summary>Throws ArgumentOutOfRangeException when <paramref name="threshold"/> is below 1.</summary>
    public FeatureGuard(int threshold = DefaultThreshold)
    {
        if (threshold < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(threshold), threshold, "The threshold must be at least 1.");
        }

        Threshold = threshold;
    }

    /// <summary>The threshold this guard was made with.</summary>
    public int Threshold { get; }

    /// <summary>True once the feature reached the threshold or was disabled through <see cref="Disable"/>.</summary>
    public bool IsDisabled(string feature)
    {
        HashSet<string>? snapshot = _disabledSnapshot;
        return snapshot is not null && snapshot.Contains(feature);
    }

    /// <summary>Errors recorded for the feature in this session (0 for one never seen).</summary>
    public int FailureCount(string feature)
    {
        lock (_lock)
        {
            return _failures.TryGetValue(feature, out int count) ? count : 0;
        }
    }

    /// <summary>
    /// Records one error. The first error of a feature gives
    /// ErrorLine "T7UI {feature} error: {type}: {message}" (only when the threshold is above 1).
    /// The error that reaches the threshold gives
    /// DisabledLine "T7UI {feature} disabled: {type}: {message}" and Reason "{type}: {message}".
    /// Other errors, and errors of a feature already disabled, give an empty outcome. The
    /// message goes through LogText.OneLine.
    /// </summary>
    public GuardOutcome RecordFailure(string feature, string exceptionType, string? message)
    {
        int count;
        lock (_lock)
        {
            if (_disabled.Contains(feature))
            {
                return default;
            }

            count = (_failures.TryGetValue(feature, out int before) ? before : 0) + 1;
            _failures[feature] = count;
            if (count >= Threshold)
            {
                _ = _disabled.Add(feature);
                PublishDisabled();
            }
        }

        // Only two errors per feature ever produce text, so the strings are built outside the lock.
        bool reachedThreshold = count >= Threshold;
        if (count != 1 && !reachedThreshold)
        {
            return default;
        }

        string reason = exceptionType + ": " + LogText.OneLine(message);
        return reachedThreshold
            ? new GuardOutcome(null, "T7UI " + feature + " disabled: " + reason, reason)
            : new GuardOutcome("T7UI " + feature + " error: " + reason, null, null);
    }

    /// <summary>
    /// Switches the feature off without an error (a failed resolve). Returns true when it was
    /// not disabled before. Writes no line: the caller logs its own reason.
    /// </summary>
    public bool Disable(string feature)
    {
        lock (_lock)
        {
            if (!_disabled.Add(feature))
            {
                return false;
            }

            PublishDisabled();
            return true;
        }
    }

    // Called inside the lock after the set changed.
    private void PublishDisabled()
    {
        _disabledSnapshot = new HashSet<string>(_disabled, StringComparer.Ordinal);
    }
}
