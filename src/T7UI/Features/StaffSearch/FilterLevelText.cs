// SPDX-License-Identifier: GPL-3.0-only
using SI.Bindable;

using T7UI.Core.StaffSearch;

namespace T7UI.Features.StaffSearch;

/// <summary>
/// One tracked level text of the staff search filter editor: the selected value of a level
/// dropdown or one row of its open list. Holding the text keeps the game object alive, so its
/// pointer cannot be reused by another element while it is tracked.
/// </summary>
internal sealed class FilterLevelText
{
    internal FilterLevelText(SIText text, IntPtr owner, FilterPlace place)
    {
        Text = text;
        Owner = owner;
        Place = place;
    }

    /// <summary>The game's text element.</summary>
    internal SIText Text { get; }

    /// <summary>The level dropdown the text belongs to.</summary>
    internal IntPtr Owner { get; }

    /// <summary>Where the dropdown sits.</summary>
    internal FilterPlace Place { get; }

    /// <summary>The game's last word for this text, put back when the feature goes off.</summary>
    internal string? Word { get; set; }

    /// <summary>True while the text shows a range instead of the game's word.</summary>
    internal bool ShowsRange { get; set; }
}
