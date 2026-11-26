// SPDX-License-Identifier: GPL-3.0-only
using UnityEngine.UIElements;

namespace T7UI.Features.StaffSearch;

/// <summary>
/// A level dropdown and one element the game just made for it (its selected value or a list
/// row), passed to the guard without a closure.
/// </summary>
internal readonly struct ElementCall
{
    internal ElementCall(FilterDropdown owner, VisualElement element)
    {
        Owner = owner;
        Element = element;
    }

    internal FilterDropdown Owner { get; }

    internal VisualElement Element { get; }
}
