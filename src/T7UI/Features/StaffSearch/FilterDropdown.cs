// SPDX-License-Identifier: GPL-3.0-only
using SI.Bindable;

using T7UI.Core.StaffSearch;

namespace T7UI.Features.StaffSearch;

/// <summary>A level dropdown that matched the gate, held so its pointer stays its own while tracked.</summary>
internal sealed class FilterDropdown
{
    internal FilterDropdown(SIDropdown dropdown, FilterPlace place)
    {
        Dropdown = dropdown;
        Place = place;
    }

    /// <summary>The game's dropdown.</summary>
    internal SIDropdown Dropdown { get; }

    /// <summary>Where it sits.</summary>
    internal FilterPlace Place { get; }
}
