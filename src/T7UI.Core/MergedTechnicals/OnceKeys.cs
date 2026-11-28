// SPDX-License-Identifier: GPL-3.0-only
namespace T7UI.Core.MergedTechnicals;

/// <summary>
/// Remembers which keys (a place and an event) were already logged, so a fact is logged once
/// per place and never once per bind. Bounded: past the limit nothing more is logged.
/// </summary>
public sealed class OnceKeys
{
    private readonly HashSet<string> _seen = new(StringComparer.Ordinal);
    private readonly int _max;

    public OnceKeys(int max)
    {
        if (max <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(max));
        }

        _max = max;
    }

    /// <summary>True the first time a key is seen while there is room; false after that.</summary>
    public bool First(string key)
    {
        if (key is null || _seen.Count >= _max)
        {
            return false;
        }

        return _seen.Add(key);
    }
}
