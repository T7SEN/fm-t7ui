// SPDX-License-Identifier: GPL-3.0-only
namespace T7UI.Core;

/// <summary>
/// Remembers which features the fail-safe has switched off in this session. In the M0 proof
/// the first error switches a feature off; the error threshold arrives in P2.
/// </summary>
public sealed class FeatureGuard
{
    private readonly HashSet<string> _disabled = new(StringComparer.Ordinal);
    private readonly object _lock = new();

    // Every hook asks this on every call; while nothing has failed the answer needs no lock.
    private volatile int _disabledCount;

    /// <summary>True once a failure has switched the feature off.</summary>
    public bool IsDisabled(string feature)
    {
        if (_disabledCount == 0)
        {
            return false;
        }

        lock (_lock)
        {
            return _disabled.Contains(feature);
        }
    }

    /// <summary>
    /// Records a failure and switches the feature off. Returns the one log line to write the
    /// first time a feature fails, and null after that, so the log gets exactly one line.
    /// </summary>
    public string? RecordFailure(string feature, string exceptionType, string? message)
    {
        lock (_lock)
        {
            if (!_disabled.Add(feature))
            {
                return null;
            }

            _disabledCount = _disabled.Count;
        }

        return $"T7UI {feature} disabled: {exceptionType}: {LogText.OneLine(message)}";
    }
}
