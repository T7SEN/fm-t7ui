// SPDX-License-Identifier: GPL-3.0-only
using System.Globalization;

namespace T7UI.Core.MergedTechnicals;

/// <summary>
/// Compares displayed attribute names the way a reader of the game's language expects: the
/// culture's linguistic comparison, ignoring case (REQ-PLAYER-03). Never ordinal, so accented
/// letters sort next to their base letters.
/// </summary>
public sealed class NameComparer : IComparer<string>
{
    private readonly CompareInfo _compare;

    public NameComparer(CultureInfo culture)
    {
        Culture = culture ?? throw new ArgumentNullException(nameof(culture));
        _compare = culture.CompareInfo;
    }

    /// <summary>The culture the names are compared in.</summary>
    public CultureInfo Culture { get; }

    public int Compare(string? x, string? y)
    {
        return _compare.Compare(x, y, CompareOptions.IgnoreCase);
    }
}
