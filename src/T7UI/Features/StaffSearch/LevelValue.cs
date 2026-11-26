// SPDX-License-Identifier: GPL-3.0-only
using SI.Core;

namespace T7UI.Features.StaffSearch;

/// <summary>One value the game hands to a tracked level text, passed to the guard without a closure.</summary>
internal readonly struct LevelValue
{
    internal LevelValue(FilterLevelText entry, TypedValue? value)
    {
        Entry = entry;
        Value = value;
    }

    internal FilterLevelText Entry { get; }

    internal TypedValue? Value { get; }
}
